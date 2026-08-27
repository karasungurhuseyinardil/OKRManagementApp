using Microsoft.AspNetCore.Authorization;
using OkrManagement.Api.Services;
using OkrManagement.Common.Security;
using OkrManagement.Core.Abstractions;

namespace OkrManagement.Api.Extensions
{
    public static class AuthorizationExtensions
    {
        /// <summary>
        /// Requires any permission on the given module (e.g. any of
        /// <c>Users.View|Add|Edit|Delete</c>). Admin always satisfies the policy.
        /// </summary>
        public static AuthorizationPolicyBuilder RequireModulePermission(
            this AuthorizationPolicyBuilder builder,
            string module)
        {
            var prefix = module + ".";

            return builder.RequireAssertion(context =>
                context.User.IsInRole(AppRoles.Admin) ||
                context.User.Claims.Any(c =>
                    c.Type == AppClaimTypes.Permission &&
                    c.Value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)));
        }

        public static IServiceCollection AddCurrentUser(this IServiceCollection services)
        {
            services.AddHttpContextAccessor();
            services.AddScoped<ICurrentUserService, HttpContextCurrentUserService>();
            return services;
        }
    }
}
