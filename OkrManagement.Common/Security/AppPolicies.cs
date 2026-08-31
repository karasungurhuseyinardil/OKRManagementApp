namespace OkrManagement.Common.Security
{
    /// <summary>
    /// Authorization policy names. Each names one permission - a module and an
    /// action - and is satisfied by holding exactly that permission. Admin
    /// satisfies all of them.
    /// </summary>
    /// <remarks>
    /// Policies used to be per module, which meant any permission on a module
    /// satisfied every policy on it: a role with <c>Users.View</c> could create
    /// and delete users, and assign roles. Naming the action closes that.
    /// </remarks>
    public static class AppPolicies
    {
        /// <summary>
        /// Distinguishes a policy name from the permission it requires, so the
        /// two cannot be confused where they appear side by side.
        /// </summary>
        public const string Prefix = "Perm:";

        /// <summary>Policy name for one permission, e.g. <c>Perm:Users.Edit</c>.</summary>
        public static string For(string module, string action) => $"{Prefix}{module}.{action}";

        public const string UsersView = "Perm:Users.View";
        public const string UsersAdd = "Perm:Users.Add";
        public const string UsersEdit = "Perm:Users.Edit";
        public const string UsersDelete = "Perm:Users.Delete";

        public const string RolesAdd = "Perm:Roles.Add";
        public const string RolesEdit = "Perm:Roles.Edit";
        public const string RolesDelete = "Perm:Roles.Delete";

        public const string DepartmentsAdd = "Perm:Departments.Add";
        public const string DepartmentsEdit = "Perm:Departments.Edit";
        public const string DepartmentsDelete = "Perm:Departments.Delete";

        public const string PeriodsAdd = "Perm:Periods.Add";
        public const string PeriodsEdit = "Perm:Periods.Edit";
        public const string PeriodsDelete = "Perm:Periods.Delete";

        public const string CompanyOkrsAdd = "Perm:CompanyOKRs.Add";
        public const string CompanyOkrsEdit = "Perm:CompanyOKRs.Edit";
        public const string CompanyOkrsDelete = "Perm:CompanyOKRs.Delete";

        public const string TeamOkrsAdd = "Perm:TeamOKRs.Add";
        public const string TeamOkrsEdit = "Perm:TeamOKRs.Edit";

        public const string AuditLogsView = "Perm:AuditLogs.View";
        public const string ReportsView = "Perm:Reports.View";
        public const string OrganizationTreeView = "Perm:OrganizationTree.View";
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

        /// <summary>Every module, so startup can register a policy for each permission.</summary>
        public static readonly string[] AllModules =
        [
            Users, Roles, Departments, Periods, AuditLogs,
            Reports, CompanyOkrs, TeamOkrs, OrganizationTree
        ];

        public static readonly string[] AllActions = [View, Add, Edit, Delete];

        /// <summary>Builds a permission value, e.g. <c>Users.Edit</c>.</summary>
        public static string For(string module, string action) => $"{module}.{action}";

        /// <summary>All four CRUD permissions for a module.</summary>
        public static string[] AllFor(string module) =>
            [For(module, View), For(module, Add), For(module, Edit), For(module, Delete)];
    }
}
