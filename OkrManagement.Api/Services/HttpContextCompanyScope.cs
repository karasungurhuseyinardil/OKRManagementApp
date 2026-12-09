using System.Globalization;
using System.Security.Claims;
using OkrManagement.Common.Security;
using OkrManagement.Core.Abstractions;

namespace OkrManagement.Api.Services
{
    /// <summary>
    /// The company of the signed-in caller, from their token. An administrator
    /// is not held to one and may narrow to any company with the
    /// <c>X-Company-Id</c> header; for anyone else the header is ignored.
    /// </summary>
    public sealed class HttpContextCompanyScope : ICompanyScope
    {
        public const string CompanyHeader = "X-Company-Id";

        private readonly IHttpContextAccessor _httpContextAccessor;

        public HttpContextCompanyScope(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        private ClaimsPrincipal? Principal =>
            _httpContextAccessor.HttpContext?.User is { Identity.IsAuthenticated: true } user ? user : null;

        public bool IsCrossCompany => Principal is null || Principal.IsInRole(AppRoles.Admin);

        private int? OwnCompanyId =>
            int.TryParse(Principal?.FindFirst(AppClaimTypes.CompanyId)?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var id)
                ? id
                : null;

        private int? SelectedCompanyId =>
            int.TryParse(_httpContextAccessor.HttpContext?.Request.Headers[CompanyHeader].ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0
                ? id
                : null;

        public int? FilterCompanyId
        {
            get
            {
                if (Principal is null)
                {
                    return null;
                }

                // A token from before companies existed carries none; holding it
                // to a company that matches nothing is safer than to none at all.
                return IsCrossCompany ? SelectedCompanyId : OwnCompanyId ?? 0;
            }
        }

        public int? CurrentCompanyId => Principal is null ? null : FilterCompanyId ?? OwnCompanyId;
    }
}
