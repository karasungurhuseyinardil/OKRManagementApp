import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../core/format.dart';
import '../../core/language.dart';
import '../../core/theme.dart';
import '../../core/widgets.dart';
import '../../l10n/app_localizations.dart';
import '../dashboard/dashboard_providers.dart';
import '../okrs/okr_providers.dart';
import '../shell/account_menu.dart';
import 'inbox_providers.dart';

/// Pull-to-refresh around whatever state a list provider is in.
Widget _asyncList<T>({
  required AsyncValue<List<T>> value,
  required Future<void> Function() onRefresh,
  required VoidCallback onRetry,
  required Widget empty,
  required Widget Function(T item) item,
}) {
  return RefreshIndicator(
    onRefresh: onRefresh,
    child: ListView(
      padding: const EdgeInsets.fromLTRB(16, 8, 16, 32),
      physics: const AlwaysScrollableScrollPhysics(),
      children: switch (value) {
        AsyncData(:final value) when value.isEmpty => [empty],
        AsyncData(:final value) => [
            for (final entry in value) Padding(padding: const EdgeInsets.only(bottom: 10), child: item(entry)),
          ],
        AsyncError(:final error) => [ErrorView(error: error, onRetry: onRetry)],
        _ => [const LoadingView()],
      },
    ),
  );
}

Future<void> _quietly(Future<Object?> future) => future.then((_) {}, onError: (_) {});

class SuggestionsScreen extends ConsumerStatefulWidget {
  const SuggestionsScreen({super.key});

  @override
  ConsumerState<SuggestionsScreen> createState() => _SuggestionsScreenState();
}

class _SuggestionsScreenState extends ConsumerState<SuggestionsScreen> {
  final _busy = <int>{};

  Future<void> _act(Suggestion suggestion, {required bool approve}) async {
    final l10n = AppLocalizations.of(context);
    if (!approve) {
      final sure = await showDialog<bool>(
        context: context,
        builder: (context) => AlertDialog(
          title: Text(l10n.declineConfirm),
          content: Text(suggestion.keyResultTitle),
          actions: [
            TextButton(onPressed: () => Navigator.pop(context, false), child: Text(l10n.cancel)),
            FilledButton(onPressed: () => Navigator.pop(context, true), child: Text(l10n.decline)),
          ],
        ),
      );
      if (sure != true) return;
    }

    setState(() => _busy.add(suggestion.id));
    final repository = ref.read(inboxRepositoryProvider);
    try {
      final message = approve ? await repository.approve(suggestion.id) : await repository.decline(suggestion.id);
      ref.invalidate(suggestionsProvider);
      if (approve) {
        // Accepting adds work to this user's objectives.
        ref.invalidate(objectivesProvider);
        ref.invalidate(dashboardProvider);
      }
      if (mounted && message != null) showMessage(context, message);
    } catch (error) {
      if (mounted) showMessage(context, apiErrorText(l10n, error));
    } finally {
      if (mounted) setState(() => _busy.remove(suggestion.id));
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);

    return Scaffold(
      appBar: AppBar(title: Text(l10n.navSuggestions), actions: const [AccountMenu()]),
      body: _asyncList(
        value: ref.watch(suggestionsProvider),
        onRefresh: () => _quietly(ref.refresh(suggestionsProvider.future)),
        onRetry: () => ref.invalidate(suggestionsProvider),
        empty: EmptyView(icon: Icons.inbox_outlined, text: l10n.suggestionsEmpty),
        item: (suggestion) {
          final busy = _busy.contains(suggestion.id);
          return Card(
            child: Padding(
              padding: const EdgeInsets.all(16),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(l10n.suggestionFrom(suggestion.sender),
                      style: const TextStyle(fontSize: 12, color: AppColors.textTertiary)),
                  const SizedBox(height: 4),
                  Text(suggestion.keyResultTitle, style: const TextStyle(fontSize: 15, fontWeight: FontWeight.w600)),
                  const SizedBox(height: 12),
                  Row(children: [
                    Expanded(
                      child: OutlinedButton(
                        onPressed: busy ? null : () => _act(suggestion, approve: false),
                        child: Text(l10n.decline),
                      ),
                    ),
                    const SizedBox(width: 12),
                    Expanded(
                      child: FilledButton(
                        style: FilledButton.styleFrom(minimumSize: const Size.fromHeight(40)),
                        onPressed: busy ? null : () => _act(suggestion, approve: true),
                        child: Text(l10n.approve),
                      ),
                    ),
                  ]),
                ],
              ),
            ),
          );
        },
      ),
    );
  }
}

class NotificationsScreen extends ConsumerWidget {
  const NotificationsScreen({super.key});

  Future<void> _refreshAll(WidgetRef ref) async {
    ref.invalidate(unreadCountProvider);
    await _quietly(ref.refresh(notificationsProvider.future));
  }

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final language = ref.watch(languageProvider);
    final notifications = ref.watch(notificationsProvider);
    final hasUnread = notifications.value?.any((n) => !n.isRead) ?? false;

    Future<void> run(Future<void> Function() action) async {
      try {
        await action();
      } catch (error) {
        if (context.mounted) showMessage(context, apiErrorText(l10n, error));
      }
      ref.invalidate(notificationsProvider);
      ref.invalidate(unreadCountProvider);
    }

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.navNotifications),
        actions: [
          if (hasUnread)
            IconButton(
              tooltip: l10n.markAllRead,
              icon: const Icon(Icons.done_all),
              onPressed: () => run(ref.read(inboxRepositoryProvider).markAllRead),
            ),
          const AccountMenu(),
        ],
      ),
      body: _asyncList(
        value: notifications,
        onRefresh: () => _refreshAll(ref),
        onRetry: () => ref.invalidate(notificationsProvider),
        empty: EmptyView(icon: Icons.notifications_none, text: l10n.notificationsEmpty),
        item: (notification) => Card(
          child: ListTile(
            contentPadding: const EdgeInsets.symmetric(horizontal: 16, vertical: 4),
            leading: Icon(
              notification.isRead ? Icons.notifications_none : Icons.notifications_active,
              color: notification.isRead ? AppColors.textMuted : AppColors.primary,
            ),
            title: Text(
              notification.message,
              style: TextStyle(
                fontSize: 14,
                fontWeight: notification.isRead ? FontWeight.normal : FontWeight.w600,
                color: notification.isRead ? AppColors.textSecondary : AppColors.textPrimary,
              ),
            ),
            subtitle: Text(formatShortDate(notification.createdDate, language),
                style: const TextStyle(fontSize: 12, color: AppColors.textMuted)),
            onTap: () async {
              if (!notification.isRead) {
                await run(() => ref.read(inboxRepositoryProvider).markRead(notification.id));
              }
              final target = routeForLink(notification.link);
              if (target != null && context.mounted) context.go(target);
            },
          ),
        ),
      ),
    );
  }
}

/// The web pages the API links notifications to, and their place here.
const _linkRoutes = {
  '/pending-okrs': '/suggestions',
  '/team-okrs': '/team',
  '/my-okrs': '/okrs',
};

/// Where a notification's web link leads in this app, if anywhere.
String? routeForLink(String? link) => link == null ? null : _linkRoutes[Uri.tryParse(link)?.path ?? link];

class TeamScreen extends ConsumerWidget {
  const TeamScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);

    return Scaffold(
      appBar: AppBar(title: Text(l10n.navTeam), actions: const [AccountMenu()]),
      body: _asyncList(
        value: ref.watch(teamProvider),
        onRefresh: () => _quietly(ref.refresh(teamProvider.future)),
        onRetry: () => ref.invalidate(teamProvider),
        empty: EmptyView(icon: Icons.groups_outlined, text: l10n.teamEmpty),
        item: (member) => Card(
          child: ListTile(
            leading: CircleAvatar(
              backgroundColor: AppColors.primaryStrong,
              foregroundColor: Colors.white,
              child: Text(member.name.isEmpty ? '?' : member.name[0].toUpperCase()),
            ),
            title: Text(member.name),
            subtitle: member.department == null
                ? null
                : Text(member.department!, style: const TextStyle(color: AppColors.textTertiary)),
            trailing: const Icon(Icons.chevron_right, color: AppColors.textMuted),
            onTap: () => context.go('/team/${member.id}?name=${Uri.encodeQueryComponent(member.name)}'),
          ),
        ),
      ),
    );
  }
}
