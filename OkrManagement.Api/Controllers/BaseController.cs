using Microsoft.AspNetCore.Mvc;
using OkrManagement.Core.Localization;
using OkrManagement.Core.Utilities.Results;

// Disambiguates from Microsoft.AspNetCore.Http.IResult, which is in scope
// via ImplicitUsings in a web project.
using IResult = OkrManagement.Core.Utilities.Results.IResult;

namespace OkrManagement.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public abstract class BaseController : ControllerBase
    {
        /// <summary>
        /// The single place a business message turns into words: results carry
        /// keys, and the language of the request decides how they read.
        /// </summary>
        private IMessageLocalizer Localizer =>
            HttpContext.RequestServices.GetRequiredService<IMessageLocalizer>();

        private string Say(IResult result) => Localizer.Render(result.Message, result.MessageArgs);

        /// <summary>
        /// Maps a business result onto an HTTP response so controllers do not
        /// repeat the same success/error branch in every action. Failures carry
        /// the status code the business layer chose.
        /// </summary>
        protected IActionResult HandleResult(IResult result) =>
            result is IErrorResult error
                ? StatusCode(error.StatusCode, new { message = Say(error) })
                : Ok(new { message = Say(result) });

        /// <summary>Success payload: <c>{ message, data }</c>.</summary>
        protected IActionResult HandleResult<T>(IDataResult<T> result) =>
            result is IErrorResult error
                ? StatusCode(error.StatusCode, new { message = Say(error) })
                : Ok(new { message = Say(result), data = result.Data });

        /// <summary>
        /// Success payload: the data alone, no envelope. For endpoints whose
        /// clients consume a bare array or object.
        /// </summary>
        protected IActionResult HandleData<T>(IDataResult<T> result) =>
            result is IErrorResult error
                ? StatusCode(error.StatusCode, new { message = Say(error) })
                : Ok(result.Data);
    }
}
