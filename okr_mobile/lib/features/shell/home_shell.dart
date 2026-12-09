import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../l10n/app_localizations.dart';
import '../inbox/inbox_providers.dart';

/// Branch order in the router. "More" holds the rest, each page in it shown
/// only to those who may open it.
abstract final class Branch {
  static const dashboard = 0;
  static const okrs = 1;
  static const suggestions = 2;
  static const notifications = 3;
  static const more = 4;
}

class HomeShell extends ConsumerWidget {
  const HomeShell({super.key, required this.shell});

  final StatefulNavigationShell shell;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final unread = ref.watch(unreadCountProvider).value ?? 0;

    final branches = [
      Branch.dashboard,
      Branch.okrs,
      Branch.suggestions,
      Branch.notifications,
      Branch.more,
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
      NavigationDestination(
        icon: const Icon(Icons.apps_outlined),
        selectedIcon: const Icon(Icons.apps),
        label: l10n.navMore,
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
