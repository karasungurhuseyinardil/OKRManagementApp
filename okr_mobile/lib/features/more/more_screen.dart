import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../core/access.dart';
import '../../core/auth/auth_controller.dart';
import '../../core/theme.dart';
import '../../l10n/app_localizations.dart';
import '../../routes.dart';
import '../shell/account_menu.dart';

/// The pages that do not need a tab of their own, each shown only to those
/// who may open it.
class MoreScreen extends ConsumerWidget {
  const MoreScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final auth = ref.watch(authProvider);
    if (auth is! SignedIn) return const SizedBox.shrink();
    final session = auth.session;

    final entries = [
      if (canSeeTeam(session)) (Icons.groups_outlined, l10n.navTeam, l10n.moreTeamSub, Routes.team),
      (Icons.business_outlined, l10n.navCompanyOkrs, l10n.moreCompanySub, Routes.companyOkrs),
      if (canSeeOrgTree(session)) (Icons.account_tree_outlined, l10n.navOrgTree, l10n.moreOrgSub, Routes.orgTree),
      if (canSeeReports(session)) (Icons.bar_chart, l10n.navReports, l10n.moreReportsSub, Routes.reports),
      if (canSeeAdmin(session)) (Icons.admin_panel_settings_outlined, l10n.navAdmin, l10n.moreAdminSub, Routes.admin),
    ];

    return Scaffold(
      appBar: AppBar(title: Text(l10n.navMore), actions: const [AccountMenu()]),
      body: ListView(
        padding: const EdgeInsets.fromLTRB(16, 8, 16, 32),
        children: [
          for (final (icon, title, subtitle, route) in entries)
            Padding(
              padding: const EdgeInsets.only(bottom: 10),
              child: Card(
                child: ListTile(
                  contentPadding: const EdgeInsets.symmetric(horizontal: 16, vertical: 6),
                  leading: Icon(icon, color: AppColors.primary),
                  title: Text(title, style: const TextStyle(fontWeight: FontWeight.w600)),
                  subtitle: Text(subtitle, style: const TextStyle(fontSize: 12, color: AppColors.textTertiary)),
                  trailing: const Icon(Icons.chevron_right, color: AppColors.textMuted),
                  onTap: () => context.go(route),
                ),
              ),
            ),
        ],
      ),
    );
  }
}
