/**
 * Which permissions open which parts of the app.
 *
 * The API decides per endpoint. These keep the navigation and the pages from
 * offering what the API would then refuse - and from hiding what it would allow.
 */

// Each of these is a tab in the Admin Panel, so any one of them makes it useful.
export const ADMIN_PANEL_PERMISSIONS = [
    'Users.View',
    'Roles.View',
    'Departments.View',
    'Periods.View',
    'AuditLogs.View'
];

export const canOpenAdminPanel = (hasPermission) =>
    ADMIN_PANEL_PERMISSIONS.some((permission) => hasPermission(permission));
