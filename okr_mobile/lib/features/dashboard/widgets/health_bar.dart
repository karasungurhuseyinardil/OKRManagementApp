import 'package:flutter/material.dart';

import '../../../core/format.dart';
import '../../../core/theme.dart';
import '../../../l10n/app_localizations.dart';
import '../dashboard_models.dart';
import 'health_style.dart';
import 'section_card.dart';

/// Objectives by health: one segmented bar, with the counts listed under it
/// so nobody has to measure segments. Same form as the web dashboard.
class HealthBar extends StatelessWidget {
  const HealthBar({super.key, required this.health, required this.language});

  final HealthCounts health;
  final String language;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final total = health.total;

    if (total == 0) {
      return EmptyNote(l10n.healthEmpty);
    }

    final present = Health.values.where((key) => health[key] > 0).toList();

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Semantics(
          label: Health.values.map((key) => '${healthLabel(l10n, key)}: ${health[key]}').join(', '),
          child: ClipRRect(
            borderRadius: BorderRadius.circular(4),
            child: SizedBox(
              height: 14,
              child: Row(
                // Stretch: a childless ColoredBox takes the smallest height it
                // is allowed, which in a loose row is none at all.
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  for (var i = 0; i < present.length; i++) ...[
                    if (i > 0) const SizedBox(width: 2),
                    Expanded(
                      key: ValueKey('health-segment-${present[i].wire}'),
                      flex: health[present[i]],
                      child: ColoredBox(color: HealthStyle.of(present[i]).color),
                    ),
                  ],
                ],
              ),
            ),
          ),
        ),
        const SizedBox(height: 14),
        for (final key in Health.values) _LegendRow(health: key, count: health[key], total: total, language: language),
        const SizedBox(height: 8),
        Text(l10n.healthHint, style: const TextStyle(fontSize: 12, color: AppColors.textMuted)),
      ],
    );
  }
}

class _LegendRow extends StatelessWidget {
  const _LegendRow({required this.health, required this.count, required this.total, required this.language});

  final Health health;
  final int count;
  final int total;
  final String language;

  @override
  Widget build(BuildContext context) {
    final style = HealthStyle.of(health);
    final share = formatPercent((count * 100 / total).round(), language);

    return Opacity(
      opacity: count == 0 ? 0.5 : 1,
      child: Padding(
        padding: const EdgeInsets.symmetric(vertical: 4),
        child: Row(
          children: [
            Container(
              width: 10,
              height: 10,
              decoration: BoxDecoration(color: style.color, borderRadius: BorderRadius.circular(2)),
            ),
            const SizedBox(width: 8),
            Icon(style.icon, size: 16, color: AppColors.textSecondary),
            const SizedBox(width: 8),
            Expanded(
              child: Text(healthLabel(AppLocalizations.of(context), health),
                  style: const TextStyle(color: AppColors.textSecondary)),
            ),
            Text('$count',
                style: const TextStyle(fontWeight: FontWeight.w600, fontFeatures: [FontFeature.tabularFigures()])),
            SizedBox(
              width: 52,
              child: Text(share,
                  textAlign: TextAlign.right,
                  style: const TextStyle(color: AppColors.textTertiary, fontFeatures: [FontFeature.tabularFigures()])),
            ),
          ],
        ),
      ),
    );
  }
}
