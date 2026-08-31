namespace OkrManagement.Common.Security
{
    /// <summary>
    /// Authorization policy names. Each maps to a permission module in
    /// <see cref="AppPermissions"/>; Admin satisfies all of them.
    /// </summary>
    public static class AppPolicies
    {
        public const string ManageUsers = "ManageUsers";
        public const string ManageRoles = "ManageRoles";
        public const string ManageDepartments = "ManageDepartments";
        public const string ManagePeriods = "ManagePeriods";
        public const string ViewAuditLogs = "ViewAuditLogs";
        public const string ViewReports = "ViewReports";

        /// <summary>Writing company objectives. Read stays open to any signed-in user.</summary>
        public const string ManageCompanyOkrs = "ManageCompanyOkrs";

        /// <summary>Writing department objectives - the objectives a manager files for a team.</summary>
        public const string ManageTeamOkrs = "ManageTeamOkrs";

        public const string ViewOrganizationTree = "ViewOrganizationTree";
    }

    /// <summary>
    /// Permission modules and actions. This list is the single source of truth
    /// for what may appear in <c>Role.Permissions</c>; the seeder and the
    /// frontend permission matrix must stay in sync with it.
    /// </summary>
    public static class AppPermissions
    {
        public const string Users = "Users";
        public const string Roles = "Roles";
        public const string Departments = "Departments";
        public const string Periods = "Periods";
        public const string AuditLogs = "AuditLogs";
        public const string Reports = "Reports";
        public const string CompanyOkrs = "CompanyOKRs";
        public const string TeamOkrs = "TeamOKRs";
        public const string OrganizationTree = "OrganizationTree";

        public const string View = "View";
        public const string Add = "Add";
        public const string Edit = "Edit";
        public const string Delete = "Delete";

        /// <summary>Builds a permission value, e.g. <c>Users.Edit</c>.</summary>
        public static string For(string module, string action) => $"{module}.{action}";

        /// <summary>All four CRUD permissions for a module.</summary>
        public static string[] AllFor(string module) =>
            [For(module, View), For(module, Add), For(module, Edit), For(module, Delete)];
    }
}
