using OkrManagement.Api.Services;
using OkrManagement.Business.Constants;
using OkrManagement.Core.Localization;

namespace OkrManagement.Api.Middleware
{
    /// <summary>
    /// Until the database is ready, answers every call with a 503 that says so,
    /// instead of letting it run into a missing table or a connection timeout.
    /// </summary>
    public class DatabaseReadyMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly DatabaseInitializer _database;

        public DatabaseReadyMiddleware(RequestDelegate next, DatabaseInitializer database)
        {
            _next = next;
            _database = database;
        }

        public async Task InvokeAsync(HttpContext context, IMessageLocalizer localizer)
        {
            if (_database.State == DatabaseState.Ready || context.Request.Path.StartsWithSegments("/health"))
            {
                await _next(context);
                return;
            }

            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            context.Response.Headers.RetryAfter = "15";
            await context.Response.WriteAsJsonAsync(new { message = localizer.Render(Messages.DatabaseUnavailable) });
        }
    }
}
