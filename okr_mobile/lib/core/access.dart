/// What a signed-in user may open, by the same permissions the API checks.
/// The screens hide what these rule out; the API refuses it either way.
library;

import 'auth/session.dart';

/// Direct reports and the organisation tree are both read through
/// `User/subordinates`, which OrganizationTree.View opens.
bool canSeeTeam(Session session) => session.can('OrganizationTree.View');

bool canSeeOrgTree(Session session) => session.can('OrganizationTree.View');

bool canSeeReports(Session session) => session.can('Reports.View');

/// Any of these opens the admin area; each shows only its own tab.
const adminViewPermissions = ['Users.View', 'Roles.View', 'Departments.View', 'Periods.View', 'AuditLogs.View'];

bool canSeeAdmin(Session session) => adminViewPermissions.any(session.can);

/// Giving someone a role other than the plain user role takes the same
/// permission as assigning one: Users.Delete, or the admin role.
bool canGrantRoles(Session session) => session.can('Users.Delete');

/// Roles and periods are shared by every company, so only the administrator
/// may change them; anyone else with the permission still sees them.
bool canChangeShared(Session session, String permission) => session.isAdmin && session.can(permission);
