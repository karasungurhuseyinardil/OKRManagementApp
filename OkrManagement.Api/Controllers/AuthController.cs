using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using OkrManagement.Business.Abstract;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.ViewModel.Authentication;

namespace OkrManagement.Api.Controllers
{
    [ApiController]
    public class AuthController : BaseController
    {
        private readonly IAuthenticationService _authenticationService;

        public AuthController(IAuthenticationService authenticationService)
        {
            _authenticationService = authenticationService;
        }

        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] UserLoginViewModel userLogin)
        {
            var result = await _authenticationService.Login(userLogin);

            if (result is SuccessDataResult<string> successResult)
            {
                return Ok(new { Token = successResult.Data, Message = successResult.Message });
            }
            else if (result is ErrorResult errorResult)
            {
                return StatusCode(errorResult.StatusCode, errorResult.Message);
            }

            return StatusCode((int)HttpStatusCode.InternalServerError, "İşlem hatası");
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