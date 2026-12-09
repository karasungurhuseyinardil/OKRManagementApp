using Microsoft.AspNetCore.Authorization;
using OkrManagement.Api.Services;
using OkrManagement.Common.Security;
using OkrManagement.Core.Abstractions;

namespace OkrManagement.Api.Extensions
{
    public static class AuthorizationExtensions
    {
        /// <summary>
        /// Requires one exact permission, e.g. <c>Users.Edit</c>. Admin always
        /// satisfies the policy.
        /// </summary>
        /// <remarks>
        /// Exact, not by module prefix: matching the prefix would let a role
        /// holding only <c>Users.View</c> through a policy meant for
        /// <c>Users.Delete</c>.
        /// </remarks>
        public static AuthorizationPolicyBuilder RequirePermission(
            this AuthorizationPolicyBuilder builder,
            string module,
            string action)
        {
            var permission = AppPermissions.For(module, action);

            return builder.RequireAssertion(context =>
                context.User.IsInRole(AppRoles.Admin) ||
                context.User.Claims.Any(c =>
                    c.Type == AppClaimTypes.Permission &&
                    string.Equals(c.Value, permission, StringComparison.OrdinalIgnoreCase)));
        }

        public static IServiceCollection AddCurrentUser(this IServiceCollection services)
        {
            services.AddHttpContextAccessor();
            services.AddScoped<ICurrentUserService, HttpContextCurrentUserService>();
            services.AddScoped<ICompanyScope, HttpContextCompanyScope>();
            return services;
        }
    }
}
