using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using OkrManagement.Business.Abstract;
using OkrManagement.Business.Constants;
using OkrManagement.Business.Options;
using OkrManagement.Common.Enum;
using OkrManagement.Core.Localization;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.Authentication;
using OkrManagement.Common.Security;

namespace OkrManagement.Business.Concrete
{
    public class PasswordResetManager : IPasswordResetService
    {
        private readonly IUserDal _userDal;
        private readonly IPasswordResetTokenDal _resetTokenDal;
        private readonly IRefreshTokenDal _refreshTokenDal;
        private readonly IEmailSender _emailSender;
        private readonly IMessageLocalizer _localizer;
        private readonly IAuditLogService _auditLog;
        private readonly PasswordResetOptions _options;
        private readonly ILoginAttemptLimiter _attempts;
        private readonly ILogger<PasswordResetManager> _logger;

        public PasswordResetManager(
            IUserDal userDal,
            IPasswordResetTokenDal resetTokenDal,
            IRefreshTokenDal refreshTokenDal,
            IEmailSender emailSender,
            IMessageLocalizer localizer,
            IAuditLogService auditLog,
            IOptions<PasswordResetOptions> options,
            ILoginAttemptLimiter attempts,
            ILogger<PasswordResetManager> logger)
        {
            _userDal = userDal;
            _resetTokenDal = resetTokenDal;
            _refreshTokenDal = refreshTokenDal;
            _emailSender = emailSender;
            _localizer = localizer;
            _auditLog = auditLog;
            _options = options.Value;
            _attempts = attempts;
            _logger = logger;
        }

        public async Task<IResult> RequestAsync(ForgotPasswordViewModel model)
        {
            // Whatever happens below, the caller hears the same sentence: telling
            // "no such account" apart from "sent" would list the registered addresses.
            var answer = new SuccessResult(Messages.PasswordResetRequested);

            try
            {
                var email = model.Email.Trim().ToLower();
                var user = await _userDal.GetAsync(u => u.EmailAddress.ToLower() == email);

                if (user is null || !user.IsActive)
                {
                    return answer;
                }

                if (string.IsNullOrWhiteSpace(_options.ResetUrl))
                {
                    _logger.LogWarning("PasswordReset:ResetUrl is not set; no reset e-mail can be sent.");
                    return answer;
                }

                var now = DateTime.UtcNow;
                var latest = await _resetTokenDal.GetLatestIssueDateAsync(user.Id);
                if (latest is not null && latest.Value.AddSeconds(_options.ResendCooldownSeconds) > now)
                {
                    return answer;
                }

                var link = await IssueLinkAsync(user.Id, now.AddMinutes(_options.TokenMinutes));

                // In the language the request asked for: the person reading the
                // e-mail is the one who just filled in the form.
                var subject = _localizer.Render(Messages.PasswordResetEmailSubject);
                var body = _localizer.Render(Messages.PasswordResetEmailBody, [user.FirstName, link, _options.TokenMinutes]);

                try
                {
                    await _emailSender.SendAsync(new EmailMessage(user.EmailAddress, subject, body));
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Sending the password reset e-mail to user {UserId} failed.", user.Id);
                }

                return answer;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Handling a password reset request failed.");
                return new ErrorResult(Messages.UnexpectedError, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IResult> ResetAsync(ResetPasswordViewModel model)
        {
            try
            {
                var stored = await _resetTokenDal.GetByHashAsync(Hash(model.Token.Trim()));
                if (stored is null || !stored.IsUsable(DateTime.UtcNow))
                {
                    return new ErrorResult(Messages.PasswordResetLinkInvalid, (int)HttpStatusCode.BadRequest);
                }

                var user = await _userDal.GetAsync(u => u.Id == stored.UserId);
                if (user is null || !user.IsActive)
                {
                    return new ErrorResult(Messages.PasswordResetLinkInvalid, (int)HttpStatusCode.BadRequest);
                }

                // Spent first: a second click on the same link must not work even
                // if something below fails.
                stored.UsedDate = DateTime.UtcNow;
                await _resetTokenDal.UpdateAsync(stored);
                await _resetTokenDal.InvalidateAllForUserAsync(user.Id);

                user.PasswordHash = PasswordHasher.Hash(model.NewPassword);
                user.MustChangePassword = false;
                user.UpdatedDate = DateTime.UtcNow;

                // Whoever was signed in with the old password is signed out.
                user.SecurityStamp = Guid.NewGuid().ToString("N");

                await _userDal.UpdateAsync(user);
                await _refreshTokenDal.RevokeAllForUserAsync(user.Id);

                // The new password must work now, even if the old one was tried too often.
                _attempts.Reset(user.EmailAddress);

                await _auditLog.RecordAsync(AuditAction.PasswordResetByEmail, nameof(User), user.Id,
                    AuditMessages.SummaryPasswordResetByEmail, [user.EmailAddress]);

                return new SuccessResult(Messages.PasswordResetCompleted);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Resetting a password from an e-mailed link failed.");
                return new ErrorResult(Messages.PasswordResetFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<bool> SendInviteAsync(User user)
        {
            if (string.IsNullOrWhiteSpace(_options.ResetUrl))
            {
                _logger.LogWarning("PasswordReset:ResetUrl is not set; no invitation can be sent.");
                return false;
            }

            try
            {
                var link = await IssueLinkAsync(user.Id, DateTime.UtcNow.AddHours(_options.InviteTokenHours));

                var subject = _localizer.Render(Messages.InviteEmailSubject);
                var body = _localizer.Render(Messages.InviteEmailBody, [user.FirstName, link, _options.InviteTokenHours]);

                await _emailSender.SendAsync(new EmailMessage(user.EmailAddress, subject, body));
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Sending the invitation to user {UserId} failed.", user.Id);
                return false;
            }
        }

        /// <summary>
        /// A fresh single-use link for the user, valid until <paramref name="expiresAt"/>.
        /// Only the newest link works: an older e-mail sitting in an inbox stops
        /// being a way in once a new one is issued.
        /// </summary>
        private async Task<string> IssueLinkAsync(int userId, DateTime expiresAt)
        {
            await _resetTokenDal.InvalidateAllForUserAsync(userId);

            var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
                .Replace('+', '-').Replace('/', '_').TrimEnd('=');

            await _resetTokenDal.AddAsync(new PasswordResetToken
            {
                UserId = userId,
                TokenHash = Hash(token),
                CreatedDate = DateTime.UtcNow,
                ExpiresAt = expiresAt,
                IsActive = true
            });

            return $"{_options.ResetUrl}{(_options.ResetUrl.Contains('?') ? '&' : '?')}token={Uri.EscapeDataString(token)}";
        }

        /// <summary>Stored as a hash, like refresh tokens: the table alone opens nothing.</summary>
        private static string Hash(string token) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}
