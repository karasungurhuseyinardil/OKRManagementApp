import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/auth/auth_controller.dart';
import '../../l10n/app_localizations.dart';
import 'audit_tab.dart';
import 'companies_tab.dart';
import 'departments_tab.dart';
import 'periods_tab.dart';
import 'roles_tab.dart';
import 'users_tab.dart';

/// The web's admin panel: one tab per area the user may view.
class AdminScreen extends ConsumerWidget {
  const AdminScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final auth = ref.watch(authProvider);
    if (auth is! SignedIn) return const SizedBox.shrink();
    final session = auth.session;

    final tabs = [
      if (session.can('Users.View')) (l10n.adminUsers, Icons.people_outline, UsersTab(session: session)),
      if (session.can('Roles.View')) (l10n.adminRoles, Icons.shield_outlined, RolesTab(session: session)),
      if (session.can('Departments.View'))
        (l10n.adminDepartments, Icons.apartment, DepartmentsTab(session: session)),
      if (session.can('Periods.View')) (l10n.adminPeriods, Icons.date_range_outlined, PeriodsTab(session: session)),
      if (session.can('AuditLogs.View')) (l10n.adminAuditLog, Icons.history, const AuditTab()),
      if (session.isAdmin) (l10n.adminCompanies, Icons.business_outlined, const CompaniesTab()),
    ];

    return DefaultTabController(
      length: tabs.length,
      child: Scaffold(
        appBar: AppBar(
          title: Text(l10n.navAdmin),
          bottom: TabBar(
            isScrollable: true,
            tabAlignment: TabAlignment.start,
            tabs: [for (final (label, icon, _) in tabs) Tab(icon: Icon(icon, size: 20), text: label)],
          ),
        ),
        body: TabBarView(children: [for (final (_, _, body) in tabs) body]),
      ),
    );
  }
}
