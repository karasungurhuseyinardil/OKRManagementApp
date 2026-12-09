import 'package:flutter_test/flutter_test.dart';
import 'package:okr_mobile/app.dart';
import 'package:okr_mobile/core/auth/auth_controller.dart';
import 'package:okr_mobile/core/auth/session.dart';
import 'package:okr_mobile/features/dashboard/dashboard_models.dart';
import 'package:okr_mobile/features/dashboard/dashboard_providers.dart';
import 'package:okr_mobile/features/inbox/inbox_screens.dart';

Session session({
  Set<String> permissions = const {},
  Set<String> roles = const {'User'},
  bool departmentManager = false,
  bool mustChangePassword = false,
}) =>
    Session(
      userId: 3,
      firstName: 'Jane',
      lastName: 'Doe',
      email: 'jane@example.com',
      roles: roles,
      permissions: permissions,
      isDepartmentManager: departmentManager,
      mustChangePassword: mustChangePassword,
    );

void main() {
  group('redirect', () {
    test('waits on the splash while tokens are read', () {
      expect(redirectFor(const AuthRestoring(), Routes.dashboard), Routes.splash);
      expect(redirectFor(const AuthRestoring(), Routes.splash), isNull);
    });

    test('signed out goes to sign in, or asks for a reset link', () {
      expect(redirectFor(const SignedOut(), Routes.dashboard), Routes.login);
      expect(redirectFor(const SignedOut(), Routes.admin), Routes.login);
      expect(redirectFor(const SignedOut(), Routes.login), isNull);
      expect(redirectFor(const SignedOut(), Routes.forgotPassword), isNull);
    });

    test('an administrator-set password allows nothing but changing it', () {
      final auth = SignedIn(session(mustChangePassword: true));
      expect(redirectFor(auth, Routes.dashboard), Routes.changePassword);
      expect(redirectFor(auth, Routes.changePassword), isNull);
    });

    test('signed in leaves the sign-in pages for the dashboard', () {
      final auth = SignedIn(session());
      expect(redirectFor(auth, Routes.login), Routes.dashboard);
      expect(redirectFor(auth, Routes.changePassword), Routes.dashboard);
      expect(redirectFor(auth, Routes.forgotPassword), Routes.dashboard);
      expect(redirectFor(auth, Routes.dashboard), isNull);
    });

    test('the team pages and the chart need the organisation tree', () {
      expect(redirectFor(SignedIn(session()), '/more/team/4'), Routes.dashboard);
      expect(redirectFor(SignedIn(session()), Routes.orgTree), Routes.dashboard);
      final lead = SignedIn(session(permissions: {'OrganizationTree.View'}));
      expect(redirectFor(lead, '/more/team/4'), isNull);
      expect(redirectFor(lead, Routes.orgTree), isNull);
    });

    test('everyone reads the company objectives and the More tab', () {
      final auth = SignedIn(session());
      expect(redirectFor(auth, Routes.more), isNull);
      expect(redirectFor(auth, Routes.companyOkrs), isNull);
      expect(redirectFor(auth, '/more/company/7'), isNull);
    });

    test('reports need Reports.View', () {
      expect(redirectFor(SignedIn(session()), Routes.reports), Routes.dashboard);
      expect(redirectFor(SignedIn(session(permissions: {'Reports.View'})), Routes.reports), isNull);
    });

    test('any one admin area opens the admin page', () {
      expect(redirectFor(SignedIn(session()), Routes.admin), Routes.dashboard);
      for (final permission in ['Users.View', 'Roles.View', 'Departments.View', 'Periods.View', 'AuditLogs.View']) {
        expect(redirectFor(SignedIn(session(permissions: {permission})), Routes.admin), isNull, reason: permission);
      }
      expect(redirectFor(SignedIn(session(roles: {'Admin'})), Routes.admin), isNull);
    });

    test('a path that only starts like a guarded one is not guarded by it', () {
      expect(mayOpen(session(), '/more/teams'), isTrue);
    });
  });

  test('notification links open the matching tab', () {
    expect(routeForLink('/pending-okrs'), '/suggestions');
    expect(routeForLink('/team-okrs'), '/more/team');
    expect(routeForLink('/my-okrs'), '/okrs');
    expect(routeForLink('/company-okrs'), '/more/company');
    expect(routeForLink('/organization-tree'), '/more/org');
    expect(routeForLink('/reports'), '/more/reports');
    expect(routeForLink('/admin'), '/more/admin');
    expect(routeForLink('/somewhere-else'), isNull);
    expect(routeForLink(null), isNull);
  });

  group('scopes offered', () {
    test('everyone sees their own', () {
      expect(scopesFor(session()), [DashboardScope.me]);
    });

    test('team needs a team permission', () {
      expect(scopesFor(session(permissions: {'TeamOKRs.View'})), [DashboardScope.me, DashboardScope.team]);
    });

    test('a department manager gets the department', () {
      expect(scopesFor(session(departmentManager: true)), [DashboardScope.me, DashboardScope.department]);
    });

    test('reports and admins get everything', () {
      const all = DashboardScope.values;
      expect(scopesFor(session(permissions: {'Reports.View'})), all);
      expect(scopesFor(session(roles: {'Admin'})), all);
    });
  });
}
