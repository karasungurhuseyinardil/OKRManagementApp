using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OkrManagement.Business.Abstract;
using OkrManagement.Business.Constants;
using OkrManagement.Business.Options;
using OkrManagement.Core.Localization;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.Business.Concrete
{
    public class InviteManager : IInviteService
    {
        /// <summary>Invitations looked at in one go; the sender comes straight back for more.</summary>
        private const int BatchSize = 20;

        /// <summary>The longest the sender sleeps, so nothing waits on a missed signal for long.</summary>
        private static readonly TimeSpan LongestSleep = TimeSpan.FromMinutes(5);

        // Spaced out so a large import does not trip the mail provider's rate limit.
        private static readonly TimeSpan Gap = TimeSpan.FromMilliseconds(250);

        private readonly IUserInviteDal _inviteDal;
        private readonly IUserDal _userDal;
        private readonly IPasswordResetTokenDal _tokenDal;
        private readonly IPasswordResetService _passwordReset;
        private readonly IInviteSignal _signal;
        private readonly ILanguageContext _language;
        private readonly PasswordResetOptions _options;
        private readonly TimeProvider _clock;
        private readonly ILogger<InviteManager> _logger;

        public InviteManager(
            IUserInviteDal inviteDal,
            IUserDal userDal,
            IPasswordResetTokenDal tokenDal,
            IPasswordResetService passwordReset,
            IInviteSignal signal,
            ILanguageContext language,
            IOptions<PasswordResetOptions> options,
            ILogger<InviteManager> logger,
            TimeProvider? clock = null)
        {
            _inviteDal = inviteDal;
            _userDal = userDal;
            _tokenDal = tokenDal;
            _passwordReset = passwordReset;
            _signal = signal;
            _language = language;
            _options = options.Value;
            _logger = logger;
            _clock = clock ?? TimeProvider.System;
        }

        private DateTime Now => _clock.GetUtcNow().UtcDateTime;

        public Task QueueAsync(IReadOnlyCollection<int> userIds, string language) =>
            _inviteDal.QueueAsync(userIds, language, Now);

        public void WakeSender() => _signal.Notify();

        public async Task<IResult> ResendAsync(int userId)
        {
            try
            {
                // Read through the caller's company: someone else's user is not found.
                var user = await _userDal.GetAsync(u => u.Id == userId);
                if (user is null)
                {
                    return new ErrorResult(Messages.UserNotFound, (int)HttpStatusCode.NotFound);
                }

                if (!user.IsActive)
                {
                    return new ErrorResult(Messages.InviteUserInactive, (int)HttpStatusCode.BadRequest);
                }

                await QueueAsync([user.Id], _language.Language);
                WakeSender();
                return new SuccessResult(Messages.InviteQueued, [user.EmailAddress]);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Queueing an invitation for user {UserId} failed.", userId);
                return new ErrorResult(Messages.UnexpectedError, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<TimeSpan> SendDueAsync(CancellationToken cancellationToken)
        {
            var due = await _inviteDal.GetDueAsync(Now, BatchSize);

            foreach (var invite in due)
            {
                cancellationToken.ThrowIfCancellationRequested();

                // Every link is an e-mail, invitations and resets alike. Past the
                // day's allowance the rest wait until the oldest of those is a day old.
                var dayAgo = Now.AddDays(-1);
                if (await _tokenDal.CountIssuedSinceAsync(dayAgo) >= Math.Max(_options.MailsPerDay, 1))
                {
                    var oldest = await _tokenDal.GetOldestIssueDateSinceAsync(dayAgo) ?? Now;
                    var resume = oldest.AddDays(1).AddMinutes(1);
                    _logger.LogInformation("The day's mail allowance is used up; invitations resume at {Resume:u}.", resume);

                    foreach (var waiting in due.Where(i => i.SentDate is null))
                    {
                        waiting.NextAttemptDate = resume;
                        await _inviteDal.UpdateAsync(waiting);
                    }

                    return Until(resume);
                }

                await SendAsync(invite);
                await Task.Delay(Gap, cancellationToken);
            }

            if (due.Count == BatchSize)
            {
                return TimeSpan.Zero;
            }

            var next = await _inviteDal.GetNextDueDateAsync();
            return next is null ? LongestSleep : Until(next.Value);
        }

        private TimeSpan Until(DateTime when)
        {
            var wait = when - Now;
            return wait < TimeSpan.Zero ? TimeSpan.Zero : wait > LongestSleep ? LongestSleep : wait;
        }

        private async Task SendAsync(UserInvite invite)
        {
            var user = await _userDal.GetAsync(u => u.Id == invite.UserId);

            // Switched off since being invited: nothing to send, and nothing to retry.
            if (user is null || !user.IsActive)
            {
                await _inviteDal.HardDeleteAsync(invite);
                return;
            }

            _language.Use(invite.Language);

            invite.Attempts++;
            if (await _passwordReset.SendInviteAsync(user))
            {
                invite.SentDate = Now;
                invite.LastError = null;
            }
            else
            {
                // 2, 4, 8 ... minutes, at most six hours, then left for someone to resend.
                var minutes = Math.Min(Math.Pow(2, invite.Attempts), 360);
                invite.NextAttemptDate = Now.AddMinutes(minutes);
                invite.LastError = "Sending failed; see the API log.";
                _logger.LogWarning("Invitation to user {UserId} failed (attempt {Attempt} of {Max}).",
                    user.Id, invite.Attempts, UserInvite.MaxAttempts);
            }

            await _inviteDal.UpdateAsync(invite);
        }
    }
}
