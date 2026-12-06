import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../app.dart' show Routes;

import '../../core/auth/auth_controller.dart';
import '../../core/auth/session.dart';
import '../../core/format.dart';
import '../../core/language.dart';
import '../../core/theme.dart';
import '../../core/widgets.dart';
import '../shell/account_menu.dart';
import '../shell/home_shell.dart' show canSeeTeam;
import '../../l10n/app_localizations.dart';
import 'dashboard_models.dart';
import 'dashboard_providers.dart';
import 'widgets/attention_list.dart';
import 'widgets/breakdown_list.dart';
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
        actions: const [AccountMenu()],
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
                  AsyncData(:final value) => _content(context, value, language, auth.session),
                  AsyncError(:final error) => [
                      ErrorView(error: error, onRetry: () => ref.invalidate(dashboardProvider(scope))),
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

  List<Widget> _content(BuildContext context, DashboardData data, String language, Session session) {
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
      if (data.breakdownBy case final by?) ...[
        _breakdown(context, data.breakdown, by, language, session),
        gap,
      ],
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

  Widget _breakdown(
    BuildContext context,
    List<BreakdownRow> rows,
    BreakdownBy by,
    String language,
    Session session,
  ) {
    final l10n = AppLocalizations.of(context);

    return switch (by) {
      // Each department opens onto its people.
      BreakdownBy.department => SectionCard(
          title: l10n.breakdownDepartmentsTitle,
          subtitle: rows.any((row) => row.id != null) ? l10n.breakdownDepartmentHint : null,
          child: BreakdownList(
            rows: rows,
            by: by,
            language: language,
            onTap: (row) => showDepartmentPeople(context, row, language),
          ),
        ),
      // A person opens onto their objectives where the team tab would let
      // the user go anyway; the user's own row goes to My OKRs.
      BreakdownBy.user => SectionCard(
          title: l10n.breakdownPeopleTitle,
          child: BreakdownList(
            rows: rows,
            by: by,
            language: language,
            onTap: canSeeTeam(session)
                ? (row) => context.go(row.id == session.userId
                    ? Routes.okrs
                    : '${Routes.team}/${row.id}?name=${Uri.encodeQueryComponent(row.name)}')
                : null,
          ),
        ),
    };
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
