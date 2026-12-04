import 'package:flutter/material.dart';

import '../../../core/format.dart';
import '../../../core/theme.dart';
import '../../../l10n/app_localizations.dart';
import '../dashboard_models.dart';

/// The four headline numbers, two by two.
class KpiGrid extends StatelessWidget {
  const KpiGrid({super.key, required this.summary, required this.language});

  final DashboardSummary summary;
  final String language;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final tiles = [
      _Kpi(
        label: l10n.kpiProgress,
        value: formatPercent(summary.averageProgress, language),
        sub: l10n.kpiProgressSub(formatPercent(summary.expectedProgress, language)),
        icon: Icons.trending_up,
      ),
      _Kpi(
        label: l10n.kpiObjectives,
        value: '${summary.objectiveCount}',
        sub: l10n.kpiObjectivesSub(summary.keyResultCount),
        icon: Icons.flag_outlined,
      ),
      _Kpi(
        label: l10n.kpiBehind,
        value: '${summary.behindCount}',
        sub: l10n.kpiBehindSub,
        icon: Icons.warning_amber_rounded,
      ),
      _Kpi(
        label: l10n.kpiDueSoon,
        value: '${summary.dueSoonCount}',
        sub: l10n.kpiDueSoonSub,
        icon: Icons.event_outlined,
      ),
    ];

    return LayoutBuilder(builder: (context, constraints) {
      final columns = constraints.maxWidth >= 640 ? 4 : 2;
      const gap = 12.0;
      final width = (constraints.maxWidth - gap * (columns - 1)) / columns;
      return Wrap(
        spacing: gap,
        runSpacing: gap,
        children: [for (final tile in tiles) SizedBox(width: width, child: tile)],
      );
    });
  }
}

class _Kpi extends StatelessWidget {
  const _Kpi({required this.label, required this.value, required this.sub, required this.icon});

  final String label;
  final String value;
  final String sub;
  final IconData icon;

  @override
  Widget build(BuildContext context) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(14),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Icon(icon, size: 16, color: AppColors.textTertiary),
                const SizedBox(width: 6),
                Expanded(
                  child: Text(label,
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                      style: const TextStyle(fontSize: 13, color: AppColors.textSecondary)),
                ),
              ],
            ),
            const SizedBox(height: 8),
            Text(value,
                style: const TextStyle(
                  fontSize: 26,
                  fontWeight: FontWeight.w700,
                  fontFeatures: [FontFeature.tabularFigures()],
                )),
            const SizedBox(height: 4),
            Text(sub,
                maxLines: 2,
                overflow: TextOverflow.ellipsis,
                style: const TextStyle(fontSize: 12, color: AppColors.textTertiary)),
          ],
        ),
      ),
    );
  }
}
