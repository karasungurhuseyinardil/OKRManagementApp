import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../core/auth/auth_controller.dart';
import '../../core/auth/session.dart';
import '../../l10n/app_localizations.dart';
import '../inbox/inbox_providers.dart';

/// The team tab lists who reports to the user, which the API opens with
/// OrganizationTree.View.
bool canSeeTeam(Session session) => session.can('OrganizationTree.View');

/// Branch order in the router. The team branch always exists; its tab shows
/// only to those who may open it.
abstract final class Branch {
  static const dashboard = 0;
  static const okrs = 1;
  static const suggestions = 2;
  static const notifications = 3;
  static const team = 4;
}

class HomeShell extends ConsumerWidget {
  const HomeShell({super.key, required this.shell});

  final StatefulNavigationShell shell;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final auth = ref.watch(authProvider);
    final showTeam = auth is SignedIn && canSeeTeam(auth.session);
    final unread = ref.watch(unreadCountProvider).value ?? 0;

    final branches = [
      Branch.dashboard,
      Branch.okrs,
      Branch.suggestions,
      Branch.notifications,
      if (showTeam) Branch.team,
    ];

    final destinations = [
      NavigationDestination(
        icon: const Icon(Icons.insights_outlined),
        selectedIcon: const Icon(Icons.insights),
        label: l10n.navDashboard,
      ),
      NavigationDestination(
        icon: const Icon(Icons.flag_outlined),
        selectedIcon: const Icon(Icons.flag),
        label: l10n.navOkrs,
      ),
      NavigationDestination(
        icon: const Icon(Icons.inbox_outlined),
        selectedIcon: const Icon(Icons.inbox),
        label: l10n.navSuggestions,
      ),
      NavigationDestination(
        icon: Badge(
          isLabelVisible: unread > 0,
          label: Text(unread > 99 ? '99+' : '$unread'),
          child: const Icon(Icons.notifications_none),
        ),
        selectedIcon: Badge(
          isLabelVisible: unread > 0,
          label: Text(unread > 99 ? '99+' : '$unread'),
          child: const Icon(Icons.notifications),
        ),
        label: l10n.navNotifications,
        tooltip: unread > 0 ? l10n.unreadBadge(unread) : null,
      ),
      if (showTeam)
        NavigationDestination(
          icon: const Icon(Icons.groups_outlined),
          selectedIcon: const Icon(Icons.groups),
          label: l10n.navTeam,
        ),
    ];

    final selected = branches.indexOf(shell.currentIndex);

    return Scaffold(
      body: shell,
      bottomNavigationBar: NavigationBar(
        selectedIndex: selected < 0 ? 0 : selected,
        labelBehavior: NavigationDestinationLabelBehavior.alwaysShow,
        destinations: destinations,
        onDestinationSelected: (index) {
          final branch = branches[index];
          // Tapping the open tab again goes back to its first page.
          shell.goBranch(branch, initialLocation: branch == shell.currentIndex);
        },
      ),
    );
  }
}
