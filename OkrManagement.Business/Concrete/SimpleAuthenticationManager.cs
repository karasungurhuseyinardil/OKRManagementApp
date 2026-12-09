using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using OkrManagement.Business.Abstract;
using OkrManagement.Business.Constants;
using OkrManagement.Business.Options;
using OkrManagement.Common.Enum;
using OkrManagement.Common.Security;
using OkrManagement.Core.Abstractions;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.Authentication;

namespace OkrManagement.Business.Concrete
{
    public class SimpleAuthenticationManager : IAuthenticationService
    {
        private const int SaltSizeBytes = 16;
        private const int HashSizeBytes = 32;
        private const int Pbkdf2Iterations = 10_000;

        private static readonly char[] RoleSeparators = [',', ';'];

        private readonly IUserService _userService;
        private readonly ITokenService _tokenService;
        private readonly IDepartmentService _departmentService;
        private readonly IUserDal _userDal;
        private readonly IRoleDal _roleDal;
        private readonly IRefreshTokenDal _refreshTokenDal;
        private readonly JwtOptions _jwtOptions;
        private readonly ICurrentUserService _currentUser;
        private readonly IAuditLogService _auditLog;
        private readonly ILogger<SimpleAuthenticationManager> _logger;
        private readonly ICompanyDal _companyDal;

        public SimpleAuthenticationManager(
            IUserService userService,
            ITokenService tokenService,
            IDepartmentService departmentService,
            IUserDal userDal,
            IRoleDal roleDal,
            IRefreshTokenDal refreshTokenDal,
            JwtOptions jwtOptions,
            ICurrentUserService currentUser,
            IAuditLogService auditLog,
            ILogger<SimpleAuthenticationManager> logger,
            ICompanyDal companyDal)
        {
            _companyDal = companyDal;
            _userService = userService;
            _tokenService = tokenService;
            _departmentService = departmentService;
            _userDal = userDal;
            _roleDal = roleDal;
            _refreshTokenDal = refreshTokenDal;
            _jwtOptions = jwtOptions;
            _currentUser = currentUser;
            _auditLog = auditLog;
            _logger = logger;
        }

        public async Task<IResult> Login(UserLoginViewModel user)
        {
            try
            {
                var userEntity = await _userDal.GetAsync(u => u.EmailAddress == user.Email);

                // Same response for "no such user" and "wrong password" so the
                // endpoint cannot be used to enumerate registered e-mail addresses.
                if (userEntity == null || !VerifyPassword(user.Password, userEntity.PasswordHash))
                {
                    return new ErrorResult(Messages.UserAuthenticationFailed, (int)HttpStatusCode.Unauthorized);
                }

                if (!userEntity.IsActive)
                {
                    return new ErrorResult(Messages.AccountInactive, (int)HttpStatusCode.Unauthorized);
                }

                return await GenerateTokenForUser(userEntity);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Login failed unexpectedly for {Email}.", user.Email);
                return new ErrorResult(Messages.UnexpectedError, (int)HttpStatusCode.InternalServerError);
            }
        }

        private async Task<IResult> GenerateTokenForUser(User userInDb)
        {
            // A company that was switched off takes its people's access with it,
            // at sign-in and at every refresh.
            var company = await _companyDal.GetAsync(c => c.Id == userInDb.CompanyId);
            if (company is null || !company.IsActive)
            {
                return new ErrorResult(Messages.AccountInactive, (int)HttpStatusCode.Unauthorized);
            }

            var roleNames = (await _userService.GetUserRoleAsync(userInDb.Id) ?? string.Empty)
                .Split(RoleSeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                // List, not array: an array resolves Contains to the
                // ReadOnlySpan overload, which EF Core cannot translate.
                .ToList();

            var isDepartmentManager = await _departmentService.IsUserDepartmentManagerAsync(userInDb.Id);

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, userInDb.Id.ToString()),
                new(ClaimTypes.Name, userInDb.FirstName ?? string.Empty),
                new(ClaimTypes.Surname, userInDb.LastName ?? string.Empty),
                new(ClaimTypes.Email, userInDb.EmailAddress ?? string.Empty),
                new(AppClaimTypes.IsDepartmentManager, isDepartmentManager ? "true" : "false"),
                new(AppClaimTypes.SecurityStamp, userInDb.SecurityStamp),
                new(AppClaimTypes.MustChangePassword, userInDb.MustChangePassword ? "true" : "false"),
                new(AppClaimTypes.CompanyId, userInDb.CompanyId.ToString(System.Globalization.CultureInfo.InvariantCulture))
            };

            claims.AddRange(roleNames.Select(role => new Claim(ClaimTypes.Role, role)));

            // One round-trip for every role the user has, instead of one per role.
            var roleEntities = await _roleDal.GetAllAsync(r => roleNames.Contains(r.Name));

            var permissions = roleEntities
                .Where(r => !string.IsNullOrWhiteSpace(r.Permissions))
                .SelectMany(r => r.Permissions!.Split(RoleSeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .Distinct(StringComparer.OrdinalIgnoreCase);

            claims.AddRange(permissions.Select(p => new Claim(AppClaimTypes.Permission, p)));

            var tokens = new AuthTokensViewModel
            {
                Token = _tokenService.GenerateToken(claims),
                AccessTokenExpiresAt = _tokenService.AccessTokenExpiresAt,
                MustChangePassword = userInDb.MustChangePassword,
                RefreshToken = await IssueRefreshTokenAsync(userInDb.Id)
            };

            return new SuccessDataResult<AuthTokensViewModel>(tokens, Messages.UserAuthenticated);
        }

        public async Task<IResult> RefreshAsync(string refreshToken)
        {
            if (string.IsNullOrWhiteSpace(refreshToken))
            {
                return new ErrorResult(Messages.RefreshTokenInvalid, (int)HttpStatusCode.Unauthorized);
            }

            try
            {
                var stored = await _refreshTokenDal.GetByHashAsync(HashRefreshToken(refreshToken));
                if (stored is null)
                {
                    return new ErrorResult(Messages.RefreshTokenInvalid, (int)HttpStatusCode.Unauthorized);
                }

                // A token that was already spent being presented again means two
                // parties hold it, and only one of them is its owner. End every
                // session rather than guess which.
                if (stored.RevokedDate is not null)
                {
                    _logger.LogWarning("A revoked refresh token was reused for user {UserId}; all sessions revoked.", stored.UserId);
                    await _refreshTokenDal.RevokeAllForUserAsync(stored.UserId);

                    return new ErrorResult(Messages.RefreshTokenInvalid, (int)HttpStatusCode.Unauthorized);
                }

                if (!stored.IsUsable(DateTime.UtcNow))
                {
                    return new ErrorResult(Messages.RefreshTokenInvalid, (int)HttpStatusCode.Unauthorized);
                }

                var user = await _userDal.GetAsync(u => u.Id == stored.UserId);
                if (user is null || !user.IsActive)
                {
                    await _refreshTokenDal.RevokeAllForUserAsync(stored.UserId);
                    return new ErrorResult(Messages.RefreshTokenInvalid, (int)HttpStatusCode.Unauthorized);
                }

                // Rotation: the presented token is spent before a new one is issued.
                stored.RevokedDate = DateTime.UtcNow;
                await _refreshTokenDal.UpdateAsync(stored);

                return await GenerateTokenForUser(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Refreshing a session failed.");
                return new ErrorResult(Messages.GeneralException, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IResult> LogoutAsync(string refreshToken)
        {
            if (string.IsNullOrWhiteSpace(refreshToken))
            {
                // Nothing to end. Signing out is not worth an error.
                return new SuccessResult(Messages.LoggedOut);
            }

            try
            {
                var stored = await _refreshTokenDal.GetByHashAsync(HashRefreshToken(refreshToken));

                if (stored is not null && stored.RevokedDate is null)
                {
                    stored.RevokedDate = DateTime.UtcNow;
                    await _refreshTokenDal.UpdateAsync(stored);
                }

                return new SuccessResult(Messages.LoggedOut);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ending a session failed.");
                return new ErrorResult(Messages.GeneralException, (int)HttpStatusCode.InternalServerError);
            }
        }

        private async Task<string> IssueRefreshTokenAsync(int userId)
        {
            // 256 bits of randomness: guessing one is not a threat worth modelling.
            var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
                .Replace('+', '-').Replace('/', '_').TrimEnd('=');

            await _refreshTokenDal.AddAsync(new RefreshToken
            {
                UserId = userId,
                TokenHash = HashRefreshToken(token),
                ExpiresAt = DateTime.UtcNow.AddDays(_jwtOptions.RefreshTokenDays),
                CreatedDate = DateTime.UtcNow,
                IsActive = true
            });

            return token;
        }

        /// <summary>
        /// Only the hash is stored, so reading the table does not hand anyone a
        /// usable session. No salt: the token is already 256 random bits, which
        /// leaves nothing for a dictionary to try.
        /// </summary>
        private static string HashRefreshToken(string token) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

        public async Task<IResult> ChangePasswordAsync(ChangePasswordViewModel model)
        {
            var userId = _currentUser.UserId;
            if (userId <= 0)
            {
                return new ErrorResult(Messages.NotAuthorized, (int)HttpStatusCode.Unauthorized);
            }

            try
            {
                var user = await _userDal.GetAsync(u => u.Id == userId);
                if (user is null)
                {
                    return new ErrorResult(Messages.UserNotFound, (int)HttpStatusCode.NotFound);
                }

                if (!VerifyPassword(model.CurrentPassword, user.PasswordHash))
                {
                    return new ErrorResult(Messages.CurrentPasswordWrong, (int)HttpStatusCode.BadRequest);
                }

                user.PasswordHash = HashPassword(model.NewPassword);
                user.UpdatedDate = DateTime.UtcNow;

                // Choosing their own password is exactly what a reset was waiting for.
                user.MustChangePassword = false;

                // Every token issued before this point stops working, including any
                // the old password may have leaked into.
                user.SecurityStamp = Guid.NewGuid().ToString("N");

                await _userDal.UpdateAsync(user);

                // The stamp kills the access tokens; without this the refresh
                // tokens would quietly mint new ones.
                await _refreshTokenDal.RevokeAllForUserAsync(user.Id);

                await _auditLog.RecordAsync(AuditAction.PasswordChanged, nameof(User), user.Id,
                    AuditMessages.SummaryPasswordChanged, [user.EmailAddress]);

                return new SuccessResult(Messages.PasswordChanged);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ChangePasswordAsync failed for user {UserId}.", userId);
                return new ErrorResult(Messages.PasswordChangeFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        /// <summary>Hashes a password with PBKDF2-HMAC-SHA256. Format: <c>base64(salt):base64(hash)</c>.</summary>
        public static string HashPassword(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSizeBytes);

            string hashed = Convert.ToBase64String(KeyDerivation.Pbkdf2(
                password: password,
                salt: salt,
                prf: KeyDerivationPrf.HMACSHA256,
                iterationCount: Pbkdf2Iterations,
                numBytesRequested: HashSizeBytes));

            return $"{Convert.ToBase64String(salt)}:{hashed}";
        }

        /// <summary>Verifies a password against a hash produced by <see cref="HashPassword"/>.</summary>
        public static bool VerifyPassword(string password, string? storedHash)
        {
            if (string.IsNullOrEmpty(storedHash))
                return false;

            var parts = storedHash.Split(':');
            if (parts.Length != 2)
                return false;

            byte[] salt;
            byte[] expected;
            try
            {
                salt = Convert.FromBase64String(parts[0]);
                expected = Convert.FromBase64String(parts[1]);
            }
            catch (FormatException)
            {
                return false;
            }

            byte[] actual = KeyDerivation.Pbkdf2(
                password: password,
                salt: salt,
                prf: KeyDerivationPrf.HMACSHA256,
                iterationCount: Pbkdf2Iterations,
                numBytesRequested: HashSizeBytes);

            // Constant-time comparison: a plain string == leaks timing information.
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
    }
}
