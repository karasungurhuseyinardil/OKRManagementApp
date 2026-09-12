using OkrManagement.Core.Localization;

namespace OkrManagement.Api.Middleware
{
    /// <summary>
    /// Reads the language off the request once, so nothing further in has to
    /// look at headers. The client sends the language the person picked in the
    /// interface; anything unrecognised falls back to the default.
    /// </summary>
    public class LanguageMiddleware
    {
        private readonly RequestDelegate _next;

        public LanguageMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, ILanguageContext language)
        {
            language.Use(context.Request.Headers.AcceptLanguage.ToString());

            await _next(context);
        }
    }
}
