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

        /// <summary>May read objectives and history belonging to other people.</summary>
        public static bool CanViewOthersOkrs(this ICurrentUserService currentUser) =>
            currentUser.HasTeamOkrPermission(AppPermissions.View);

        /// <summary>May change objectives and key results belonging to other people.</summary>
        public static bool CanEditOthersOkrs(this ICurrentUserService currentUser) =>
            currentUser.HasTeamOkrPermission(AppPermissions.Edit);

        /// <summary>
        /// May delete objectives and key results belonging to other people. Kept
        /// apart from editing on purpose: the seeded Manager role has
        /// <c>TeamOKRs.Edit</c> but not <c>TeamOKRs.Delete</c>, and a role name
        /// check could not tell the two apart.
        /// </summary>
        public static bool CanDeleteOthersOkrs(this ICurrentUserService currentUser) =>
            currentUser.HasTeamOkrPermission(AppPermissions.Delete);

        private static bool HasTeamOkrPermission(this ICurrentUserService currentUser, string action) =>
            currentUser.IsInRole(AppRoles.Admin) ||
            currentUser.HasPermission(AppPermissions.For(AppPermissions.TeamOkrs, action));
    }
}
