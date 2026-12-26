using OkrManagement.Common.Security;
using OkrManagement.Core.Abstractions;

namespace OkrManagement.Business.Extensions
{
    public static class CurrentUserExtensions
    {
        /// <summary>May read any user's record: the directory the Users tab lists.</summary>
        public static bool CanViewUsers(this ICurrentUserService currentUser) =>
            currentUser.IsInRole(AppRoles.Admin) ||
            currentUser.HasPermission(AppPermissions.For(AppPermissions.Users, AppPermissions.View));
    }
}
