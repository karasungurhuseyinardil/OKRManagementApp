using OkrManagement.Business.Constants;
using OkrManagement.Common.Security;
using OkrManagement.Core.Localization;

namespace OkrManagement.Api.Middleware
{
    /// <summary>
    /// While an account is on a password an administrator set, it may do exactly
    /// two things: choose a new password, and sign out.
    /// </summary>
    /// <remarks>
    /// Middleware rather than an authorization policy, because a policy would
    /// have to be added to every endpoint and forgotten on the next one. This
    /// sits in front of all of them.
    /// </remarks>
    public class MustChangePasswordMiddleware
    {
        private static readonly string[] AllowedPaths =
        [
            "/api/auth/change-password",
            "/api/auth/logout",
            "/api/auth/login",
            "/api/auth/refresh"
        ];

        private readonly RequestDelegate _next;

        public MustChangePasswordMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, IMessageLocalizer localizer)
        {
            var mustChange = context.User.FindFirst(AppClaimTypes.MustChangePassword)?.Value;

            if (string.Equals(mustChange, "true", StringComparison.OrdinalIgnoreCase) &&
                !IsAllowed(context.Request.Path))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;

                // The client needs to know this is not an ordinary refusal: there
                // is something the user can do about it.
                await context.Response.WriteAsJsonAsync(new
                {
                    message = localizer.Render(Messages.MustChangePasswordFirst),
                    mustChangePassword = true
                });

                return;
            }

            await _next(context);
        }

        private static bool IsAllowed(PathString path) =>
            AllowedPaths.Any(allowed => path.StartsWithSegments(allowed, StringComparison.OrdinalIgnoreCase));
    }
}
