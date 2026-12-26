import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/format.dart';
import '../../core/language.dart';
import '../../core/theme.dart';
import '../../core/widgets.dart';
import '../../l10n/app_localizations.dart';
import 'key_result_sheet.dart';
import 'okr_models.dart';
import 'okr_providers.dart';

/// One person's objectives for a period, with a period picker. Used for the
/// user's own OKRs and, read-only unless allowed, for a team member's.
class OkrListView extends ConsumerWidget {
  const OkrListView({super.key, required this.userId, required this.canEdit});

  final int userId;

  /// Whether this viewer may enter progress for this person at all. A closed
  /// period and derived progress still turn it off per key result.
  final bool canEdit;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final periods = ref.watch(periodsProvider);

    return switch (periods) {
      AsyncData(:final value) => _withPeriod(context, ref, value),
      AsyncError(:final error) => ListView(children: [
          ErrorView(error: error, onRetry: () => ref.invalidate(periodsProvider)),
        ]),
      _ => const LoadingView(),
    };
  }

  Widget _withPeriod(BuildContext context, WidgetRef ref, List<Period> periods) {
    final l10n = AppLocalizations.of(context);
    final period = resolvePeriod(periods, ref.watch(selectedPeriodProvider));
    if (period == null) {
      return ListView(children: [EmptyView(icon: Icons.event_busy, text: l10n.noObjectives)]);
    }

    final key = (userId: userId, periodId: period.id);
    final objectives = ref.watch(objectivesProvider(key));
    final language = ref.watch(languageProvider);

    return RefreshIndicator(
      onRefresh: () => ref.refresh(objectivesProvider(key).future).then((_) {}, onError: (_) {}),
      child: ListView(
        padding: const EdgeInsets.fromLTRB(16, 8, 16, 32),
        physics: const AlwaysScrollableScrollPhysics(),
        children: [
          PeriodPicker(periods: periods, selected: period),
          if (period.isClosed) ...[
            const SizedBox(height: 8),
            Row(children: [
              const Icon(Icons.lock_outline, size: 16, color: AppColors.textTertiary),
              const SizedBox(width: 6),
              Expanded(
                child: Text(l10n.periodClosedNote(period.name),
                    style: const TextStyle(fontSize: 13, color: AppColors.textTertiary)),
              ),
            ]),
          ],
          const SizedBox(height: 12),
          ...switch (objectives) {
            AsyncData(:final value) when value.isEmpty => [EmptyView(icon: Icons.flag_outlined, text: l10n.noObjectives)],
            AsyncData(:final value) => [
                for (final objective in value) ...[
                  _ObjectiveCard(
                    objective: objective,
                    language: language,
                    onOpen: (keyResult) => showKeyResultSheet(
                      context,
                      keyResult: keyResult,
                      objectiveKey: key,
                      editable: canEdit && !period.isClosed && !keyResult.isProgressDerived,
                    ),
                  ),
                  const SizedBox(height: 12),
                ],
              ],
            AsyncError(:final error) => [
                ErrorView(error: error, onRetry: () => ref.invalidate(objectivesProvider(key))),
              ],
            _ => [const LoadingView()],
          },
        ],
      ),
    );
  }
}

/// Picks the period a screen shows; every period-scoped screen shares the choice.
class PeriodPicker extends ConsumerWidget {
  const PeriodPicker({super.key, required this.periods, required this.selected});

  final List<Period> periods;
  final Period selected;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);

    return DropdownButtonFormField<int>(
      initialValue: selected.id,
      decoration: InputDecoration(
        labelText: l10n.period,
        isDense: true,
        prefixIcon: const Icon(Icons.date_range_outlined, size: 20),
      ),
      items: [
        for (final period in periods)
          DropdownMenuItem(
            value: period.id,
            child: Row(children: [
              Text(period.isCurrent ? l10n.periodCurrent(period.name) : period.name),
              if (period.isClosed) ...[
                const SizedBox(width: 6),
                const Icon(Icons.lock_outline, size: 14, color: AppColors.textTertiary),
              ],
            ]),
          ),
      ],
      onChanged: (id) {
        if (id != null) ref.read(selectedPeriodProvider.notifier).select(id);
      },
    );
  }
}

class _ObjectiveCard extends StatelessWidget {
  const _ObjectiveCard({required this.objective, required this.language, required this.onOpen});

  final Objective objective;
  final String language;
  final void Function(KeyResult keyResult) onOpen;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);

    return Card(
      clipBehavior: Clip.antiAlias,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Padding(
            padding: const EdgeInsets.fromLTRB(16, 14, 16, 12),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Row(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Expanded(
                      child: Text(objective.title, style: const TextStyle(fontSize: 16, fontWeight: FontWeight.w600)),
                    ),
                    if (objective.status != ObjectiveStatus.inProgress) ...[
                      const SizedBox(width: 8),
                      _StatusChip(objective.status),
                    ],
                  ],
                ),
                if (objective.companyObjectiveTitle != null) ...[
                  const SizedBox(height: 4),
                  Text(l10n.alignedTo(objective.companyObjectiveTitle!),
                      style: const TextStyle(fontSize: 12, color: AppColors.textTertiary)),
                ],
                const SizedBox(height: 10),
                Row(children: [
                  Expanded(child: ProgressTrack(value: objective.progress, height: 8)),
                  const SizedBox(width: 10),
                  Text(formatPercent(objective.progress, language),
                      style: const TextStyle(fontWeight: FontWeight.w600, fontFeatures: [FontFeature.tabularFigures()])),
                ]),
                const SizedBox(height: 4),
                Text(l10n.weightLabel(objective.weight),
                    style: const TextStyle(fontSize: 12, color: AppColors.textMuted)),
              ],
            ),
          ),
          const Divider(),
          if (objective.keyResults.isEmpty)
            Padding(
              padding: const EdgeInsets.all(16),
              child: Text(l10n.noKeyResults, style: const TextStyle(color: AppColors.textTertiary)),
            ),
          for (final keyResult in objective.keyResults)
            _KeyResultTile(keyResult: keyResult, language: language, onTap: () => onOpen(keyResult)),
        ],
      ),
    );
  }
}

class _KeyResultTile extends StatelessWidget {
  const _KeyResultTile({required this.keyResult, required this.language, required this.onTap});

  final KeyResult keyResult;
  final String language;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final target = keyResult.targetDate;

    return InkWell(
      onTap: onTap,
      child: Padding(
        padding: const EdgeInsets.fromLTRB(16, 10, 8, 10),
        child: Row(
          children: [
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(keyResult.title, style: const TextStyle(fontSize: 14)),
                  const SizedBox(height: 6),
                  ProgressTrack(value: keyResult.progress),
                  const SizedBox(height: 4),
                  // While others hold it, its progress is theirs and the value stands still.
                  if (keyResult.isMeasured && !keyResult.isProgressDerived)
                    Text(
                      '${formatMeasure(keyResult.currentValue ?? 0, keyResult.unit, language)}'
                      ' / ${formatMeasure(keyResult.targetValue!, keyResult.unit, language)}',
                      style: const TextStyle(
                          fontSize: 12, color: AppColors.textSecondary, fontFeatures: [FontFeature.tabularFigures()]),
                    ),
                  Row(children: [
                    if (target != null)
                      Text(l10n.dueOn(formatShortDate(target, language)),
                          style: const TextStyle(fontSize: 12, color: AppColors.textTertiary)),
                    if (keyResult.isProgressDerived) ...[
                      const SizedBox(width: 8),
                      const Icon(Icons.call_split, size: 13, color: AppColors.textTertiary),
                    ],
                  ]),
                ],
              ),
            ),
            const SizedBox(width: 12),
            SizedBox(
              width: 48,
              child: Text(formatPercent(keyResult.progress, language),
                  textAlign: TextAlign.right,
                  style: const TextStyle(fontWeight: FontWeight.w600, fontFeatures: [FontFeature.tabularFigures()])),
            ),
            const Icon(Icons.chevron_right, color: AppColors.textMuted),
          ],
        ),
      ),
    );
  }
}

class _StatusChip extends StatelessWidget {
  const _StatusChip(this.status);

  final ObjectiveStatus status;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final (label, icon, color) = switch (status) {
      ObjectiveStatus.completed => (l10n.healthCompleted, Icons.check_circle, const Color(0xFF338CED)),
      _ => (l10n.healthCancelled, Icons.block, const Color(0xFF6B6B80)),
    };

    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
      decoration: BoxDecoration(
        color: color.withValues(alpha: 0.16),
        border: Border.all(color: color.withValues(alpha: 0.45)),
        borderRadius: BorderRadius.circular(999),
      ),
      child: Row(mainAxisSize: MainAxisSize.min, children: [
        Icon(icon, size: 13, color: color),
        const SizedBox(width: 4),
        Text(label, style: const TextStyle(fontSize: 12, fontWeight: FontWeight.w600)),
      ]),
    );
  }
}
