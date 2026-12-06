import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/format.dart';
import '../../../core/theme.dart';
import '../../../core/widgets.dart';
import '../../../l10n/app_localizations.dart';
import '../dashboard_models.dart';
import '../dashboard_providers.dart';
import 'health_style.dart';
import 'section_card.dart';

/// The scope split by department or by person, read-only: average progress
/// as a bar, and how many objectives are behind. Same figures as the web
/// reports page.
class BreakdownList extends StatelessWidget {
  const BreakdownList({super.key, required this.rows, required this.by, required this.language, this.onTap});

  final List<BreakdownRow> rows;
  final BreakdownBy by;
  final String language;

  /// Called for a row that can be opened; a row is plain when this is null
  /// or the row has no id.
  final void Function(BreakdownRow row)? onTap;

  @override
  Widget build(BuildContext context) {
    if (rows.isEmpty) {
      return EmptyNote(AppLocalizations.of(context).breakdownEmpty);
    }

    return Column(
      children: [
        for (var i = 0; i < rows.length; i++) ...[
          if (i > 0) const Divider(height: 1),
          _BreakdownRowTile(
            row: rows[i],
            by: by,
            language: language,
            onTap: onTap != null && rows[i].id != null ? () => onTap!(rows[i]) : null,
          ),
        ],
      ],
    );
  }
}

class _BreakdownRowTile extends StatelessWidget {
  const _BreakdownRowTile({required this.row, required this.by, required this.language, this.onTap});

  final BreakdownRow row;
  final BreakdownBy by;
  final String language;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final objectives = l10n.breakdownObjectives(row.objectiveCount);
    final detail = switch (by) {
      BreakdownBy.department => '${l10n.breakdownPeople(row.userCount ?? 0)} · $objectives',
      BreakdownBy.user => '${row.departmentName ?? l10n.breakdownNoDepartment} · $objectives',
    };
    final empty = row.objectiveCount == 0;
    final behind = row.behindCount;
    final offTrack = row.health[Health.offTrack] > 0;
    final behindStyle = HealthStyle.of(offTrack ? Health.offTrack : Health.atRisk);

    return InkWell(
      key: ValueKey('breakdown-row-${row.id}'),
      onTap: onTap,
      borderRadius: BorderRadius.circular(8),
      child: Padding(
        padding: const EdgeInsets.symmetric(vertical: 10, horizontal: 2),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Expanded(
                  child: Text(row.name,
                      maxLines: 1, overflow: TextOverflow.ellipsis, style: const TextStyle(fontWeight: FontWeight.w500)),
                ),
                if (!empty)
                  Text(
                    formatPercent(row.averageProgress, language),
                    style: const TextStyle(fontWeight: FontWeight.w600, fontFeatures: [FontFeature.tabularFigures()]),
                  ),
                if (onTap != null) const Icon(Icons.chevron_right, size: 18, color: AppColors.textTertiary),
              ],
            ),
            const SizedBox(height: 2),
            Row(
              children: [
                Expanded(
                  child: Text(detail,
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                      style: const TextStyle(fontSize: 12, color: AppColors.textTertiary)),
                ),
                if (behind > 0) ...[
                  Icon(behindStyle.icon, size: 13, color: behindStyle.color),
                  const SizedBox(width: 4),
                  Text(l10n.breakdownBehind(behind),
                      style: const TextStyle(fontSize: 12, color: AppColors.textSecondary)),
                ],
              ],
            ),
            if (!empty) ...[
              const SizedBox(height: 8),
              ProgressTrack(value: row.averageProgress),
            ],
          ],
        ),
      ),
    );
  }
}

/// The people of one department, opened from its row in the company view.
Future<void> showDepartmentPeople(BuildContext context, BreakdownRow department, String language) {
  return showModalBottomSheet<void>(
    context: context,
    isScrollControlled: true,
    useSafeArea: true,
    showDragHandle: true,
    builder: (_) => DraggableScrollableSheet(
      expand: false,
      initialChildSize: 0.6,
      minChildSize: 0.3,
      maxChildSize: 0.95,
      builder: (context, controller) => _DepartmentPeople(
        department: department,
        language: language,
        controller: controller,
      ),
    ),
  );
}

class _DepartmentPeople extends ConsumerWidget {
  const _DepartmentPeople({required this.department, required this.language, required this.controller});

  final BreakdownRow department;
  final String language;
  final ScrollController controller;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final id = department.id!;
    final people = ref.watch(departmentPeopleProvider(id));

    return ListView(
      controller: controller,
      padding: const EdgeInsets.fromLTRB(16, 0, 16, 24),
      children: [
        Text(department.name, style: const TextStyle(fontSize: 18, fontWeight: FontWeight.w600)),
        const SizedBox(height: 8),
        switch (people) {
          AsyncData(:final value) => BreakdownList(rows: value, by: BreakdownBy.user, language: language),
          AsyncError(:final error) => ErrorView(error: error, onRetry: () => ref.invalidate(departmentPeopleProvider(id))),
          _ => const Padding(
              padding: EdgeInsets.symmetric(vertical: 40),
              child: Center(child: CircularProgressIndicator()),
            ),
        },
      ],
    );
  }
}
