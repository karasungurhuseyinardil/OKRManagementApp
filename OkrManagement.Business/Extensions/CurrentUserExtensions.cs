using OkrManagement.Common.Security;
using OkrManagement.Core.Abstractions;

namespace OkrManagement.Business.Extensions
{
    public static class CurrentUserExtensions
    {
        /// <summary>
        /// Elevated caller: may act on records they do not personally own.
        /// </summary>
        public static bool IsAdminOrManager(this ICurrentUserService currentUser) =>
            currentUser.IsInRole(AppRoles.Admin) || currentUser.IsInRole(AppRoles.Manager);
    }
}
