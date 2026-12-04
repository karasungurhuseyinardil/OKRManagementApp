import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/api/api_exception.dart';
import '../../core/auth/auth_controller.dart';
import '../../core/format.dart';
import '../../core/language.dart';
import '../../core/theme.dart';
import '../../l10n/app_localizations.dart';
import 'dashboard_models.dart';
import 'dashboard_providers.dart';
import 'widgets/attention_list.dart';
import 'widgets/health_bar.dart';
import 'widgets/kpi_grid.dart';
import 'widgets/section_card.dart';
import 'widgets/trend_chart.dart';

class DashboardScreen extends ConsumerWidget {
  const DashboardScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final auth = ref.watch(authProvider);
    if (auth is! SignedIn) {
      return const Scaffold(body: Center(child: CircularProgressIndicator()));
    }

    final scopes = scopesFor(auth.session);
    final selected = ref.watch(scopeProvider);
    final scope = scopes.contains(selected) ? selected : DashboardScope.me;
    final data = ref.watch(dashboardProvider(scope));
    final language = ref.watch(languageProvider);

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.dashboardTitle),
        actions: const [_AccountMenu()],
      ),
      body: RefreshIndicator(
        onRefresh: () => ref.refresh(dashboardProvider(scope).future).then((_) {}, onError: (_) {}),
        child: Center(
          child: ConstrainedBox(
            constraints: const BoxConstraints(maxWidth: 900),
            child: ListView(
              padding: const EdgeInsets.fromLTRB(16, 4, 16, 32),
              physics: const AlwaysScrollableScrollPhysics(),
              children: [
                if (scopes.length > 1) ...[
                  _ScopeSwitch(scopes: scopes, selected: scope),
                  const SizedBox(height: 12),
                ],
                ...switch (data) {
                  AsyncData(:final value) => _content(context, value, language),
                  AsyncError(:final error) => [
                      _ErrorView(error: ApiException.from(error), onRetry: () => ref.invalidate(dashboardProvider(scope))),
                    ],
                  _ => [
                      const Padding(
                        padding: EdgeInsets.only(top: 80),
                        child: Center(child: CircularProgressIndicator()),
                      ),
                    ],
                },
              ],
            ),
          ),
        ),
      ),
    );
  }

  List<Widget> _content(BuildContext context, DashboardData data, String language) {
    final l10n = AppLocalizations.of(context);
    final summary = data.summary;
    const gap = SizedBox(height: 16);

    return [
      Text(
        l10n.periodElapsed(summary.periodName, formatPercent(summary.elapsedPercent, language)),
        style: const TextStyle(fontSize: 13, color: AppColors.textTertiary),
      ),
      const SizedBox(height: 12),
      KpiGrid(summary: summary, language: language),
      gap,
      SectionCard(title: l10n.trendTitle, child: TrendChart(points: data.trend, language: language)),
      gap,
      SectionCard(title: l10n.healthTitle, child: HealthBar(health: summary.health, language: language)),
      gap,
      SectionCard(
        title: l10n.behindTitle,
        child: AttentionList(items: data.attention.behind, emptyText: l10n.noneBehind, language: language),
      ),
      gap,
      SectionCard(
        title: l10n.dueSoonTitle,
        child: AttentionList(items: data.attention.dueSoon, emptyText: l10n.noneDue, language: language),
      ),
    ];
  }
}

class _ScopeSwitch extends ConsumerWidget {
  const _ScopeSwitch({required this.scopes, required this.selected});

  final List<DashboardScope> scopes;
  final DashboardScope selected;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    String label(DashboardScope scope) => switch (scope) {
          DashboardScope.me => l10n.scopeMe,
          DashboardScope.team => l10n.scopeTeam,
          DashboardScope.department => l10n.scopeDepartment,
          DashboardScope.company => l10n.scopeCompany,
        };

    // Chips wrap onto a second line on a narrow phone instead of hiding a
    // scope off the edge of the screen.
    return Wrap(
      spacing: 8,
      runSpacing: 8,
      children: [
        for (final scope in scopes)
          ChoiceChip(
            label: Text(label(scope)),
            selected: scope == selected,
            showCheckmark: false,
            selectedColor: AppColors.primaryStrong,
            labelStyle: TextStyle(
              color: scope == selected ? Colors.white : AppColors.textSecondary,
              fontWeight: FontWeight.w500,
            ),
            onSelected: (_) => ref.read(scopeProvider.notifier).select(scope),
          ),
      ],
    );
  }
}

class _ErrorView extends StatelessWidget {
  const _ErrorView({required this.error, required this.onRetry});

  final ApiException error;
  final VoidCallback onRetry;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final text = error.isNetwork
        ? l10n.errorNetwork
        : error.isForbidden
            ? l10n.forbidden
            : error.message ?? l10n.errorUnexpected;

    return Padding(
      padding: const EdgeInsets.only(top: 64),
      child: Column(
        children: [
          Icon(error.isNetwork ? Icons.cloud_off : Icons.error_outline, size: 40, color: AppColors.textTertiary),
          const SizedBox(height: 12),
          Text(text, textAlign: TextAlign.center, style: const TextStyle(color: AppColors.textSecondary)),
          if (!error.isForbidden) ...[
            const SizedBox(height: 12),
            OutlinedButton(onPressed: onRetry, child: Text(l10n.retry)),
          ],
        ],
      ),
    );
  }
}

/// Language and sign-out, the only account actions this release has.
class _AccountMenu extends ConsumerWidget {
  const _AccountMenu();

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final auth = ref.watch(authProvider);
    final language = ref.watch(languageProvider);

    return PopupMenuButton<String>(
      icon: const Icon(Icons.account_circle_outlined),
      onSelected: (value) {
        if (value == 'logout') {
          ref.read(authProvider.notifier).logout();
        } else {
          ref.read(languageProvider.notifier).set(value);
        }
      },
      itemBuilder: (context) => [
        if (auth is SignedIn)
          PopupMenuItem<String>(
            enabled: false,
            child: Text(auth.session.displayName, style: const TextStyle(color: AppColors.textSecondary)),
          ),
        const PopupMenuDivider(),
        for (final option in const [('tr', 'Türkçe'), ('en', 'English')])
          CheckedPopupMenuItem<String>(value: option.$1, checked: language == option.$1, child: Text(option.$2)),
        const PopupMenuDivider(),
        PopupMenuItem<String>(
          value: 'logout',
          child: Row(children: [const Icon(Icons.logout, size: 18), const SizedBox(width: 12), Text(l10n.signOut)]),
        ),
      ],
    );
  }
}
