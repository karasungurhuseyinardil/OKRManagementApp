using System.Security.Claims;
using OkrManagement.Common.Security;
using OkrManagement.Core.Abstractions;
using OkrManagement.Core.Extensions;

namespace OkrManagement.Api.Services
{
    /// <inheritdoc cref="ICurrentUserService" />
    public sealed class HttpContextCurrentUserService : ICurrentUserService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public HttpContextCurrentUserService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

        public int UserId => Principal.GetUserId();

        public string? Email => Principal?.FindFirst(ClaimTypes.Email)?.Value;

        public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

        public bool IsInRole(string role) => Principal?.IsInRole(role) == true;

        public bool HasPermission(string permission) =>
            Principal?.HasClaim(AppClaimTypes.Permission, permission) == true;
    }
}
