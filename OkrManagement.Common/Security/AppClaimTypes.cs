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
    }
}
