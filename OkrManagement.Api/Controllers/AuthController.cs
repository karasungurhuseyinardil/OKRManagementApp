using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Net;
using OkrManagement.Business.Abstract;
using OkrManagement.Business.Constants;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.Authentication;

namespace OkrManagement.Api.Controllers
{
    [ApiController]
    public class AuthController : BaseController
    {
        /// <summary>Rate limit policy for the two anonymous password reset endpoints.</summary>
        public const string PasswordResetRateLimit = "password-reset";

        /// <summary>Rate limit policy for signing in to a demo account.</summary>
        public const string DemoLoginRateLimit = "demo-login";

        private readonly IAuthenticationService _authenticationService;
        private readonly IPasswordResetService _passwordResetService;

        public AuthController(IAuthenticationService authenticationService, IPasswordResetService passwordResetService)
        {
            _authenticationService = authenticationService;
            _passwordResetService = passwordResetService;
        }

        /// <summary>
        /// E-mails a single-use reset link. Answers the same whether or not the
        /// address is registered.
        /// </summary>
        [AllowAnonymous]
        [EnableRateLimiting(PasswordResetRateLimit)]
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordViewModel model)
        {
            return HandleResult(await _passwordResetService.RequestAsync(model));
        }

        /// <summary>Sets a new password with the token from the e-mailed link.</summary>
        [AllowAnonymous]
        [EnableRateLimiting(PasswordResetRateLimit)]
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordViewModel model)
        {
            return HandleResult(await _passwordResetService.ResetAsync(model));
        }

        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] UserLoginViewModel userLogin)
        {
            return HandleTokens(await _authenticationService.Login(userLogin));
        }

        /// <summary>Whether the login page should offer the demo accounts.</summary>
        [AllowAnonymous]
        [HttpGet("demo")]
        public async Task<IActionResult> Demo()
        {
            return Ok(new { available = await _authenticationService.IsDemoAvailableAsync() });
        }

        /// <summary>Signs in to a demo account without a password, where that is switched on.</summary>
        [AllowAnonymous]
        [EnableRateLimiting(DemoLoginRateLimit)]
        [HttpPost("demo-login")]
        public async Task<IActionResult> DemoLogin([FromBody] DemoLoginViewModel model)
        {
            return HandleTokens(await _authenticationService.DemoLoginAsync(model));
        }

        /// <summary>
        /// Trades a refresh token for a new pair. The token presented is spent,
        /// so a client must store the one that comes back.
        /// </summary>
        [AllowAnonymous]
        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequestViewModel request)
        {
            return HandleTokens(await _authenticationService.RefreshAsync(request.RefreshToken));
        }

        /// <summary>Ends this session. Anonymous: the expired access token is not the point.</summary>
        [AllowAnonymous]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout([FromBody] RefreshTokenRequestViewModel request)
        {
            var result = await _authenticationService.LogoutAsync(request.RefreshToken);

            return HandleResult(result);
        }

        private IActionResult HandleTokens(OkrManagement.Core.Utilities.Results.IResult result)
        {
            if (result is SuccessDataResult<AuthTokensViewModel> success)
            {
                return Ok(new
                {
                    success.Data.Token,
                    success.Data.RefreshToken,
                    success.Data.AccessTokenExpiresAt,
                    success.Data.MustChangePassword,
                    Message = Say(success)
                });
            }

            if (result is IErrorResult error)
            {
                return StatusCode(error.StatusCode, new { message = Say(error) });
            }

            return StatusCode(
                (int)HttpStatusCode.InternalServerError,
                new { message = Say(Messages.UnexpectedError) });
        }

        /// <summary>
        /// Changes the signed-in user's password. Succeeding revokes every token
        /// issued to them, this one included, so the client must sign in again.
        /// </summary>
        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordViewModel model)
        {
            var result = await _authenticationService.ChangePasswordAsync(model);

            return HandleResult(result);
        }
    }
}