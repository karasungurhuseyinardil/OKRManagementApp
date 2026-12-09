namespace OkrManagement.Common.Security
{
    /// <summary>
    /// Custom claim types issued by this API. Roles and identity use the
    /// standard <see cref="System.Security.Claims.ClaimTypes"/> values.
    /// </summary>
    public static class AppClaimTypes
    {
        /// <summary>A single granular permission, e.g. <c>Users.Edit</c>.</summary>
        public const string Permission = "permission";

        /// <summary>"true"/"false" - whether the user manages a department.</summary>
        public const string IsDepartmentManager = "is_department_manager";

        /// <summary>
        /// Snapshot of <c>User.SecurityStamp</c> at sign-in. A token whose stamp no
        /// longer matches the stored one is rejected, which is how a password change
        /// or a deactivation revokes tokens that have not expired yet.
        /// </summary>
        public const string SecurityStamp = "security_stamp";

        /// <summary>
        /// "true" while the account is on a password an administrator set. The
        /// API refuses everything but changing it and signing out.
        /// </summary>
        public const string MustChangePassword = "must_change_password";

        /// <summary>The company the user belongs to. Everything they read and write stays inside it.</summary>
        public const string CompanyId = "company_id";
    }
}
