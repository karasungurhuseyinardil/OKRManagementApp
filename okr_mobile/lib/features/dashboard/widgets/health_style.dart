import 'package:flutter/material.dart';

import '../../../l10n/app_localizations.dart';
import '../dashboard_models.dart';

/// The status steps of the web app's chart palette. Each one always travels
/// with its icon and its label, so colour never carries the meaning alone.
class HealthStyle {
  const HealthStyle(this.color, this.icon);

  final Color color;
  final IconData icon;

  static const _styles = {
    Health.completed: HealthStyle(Color(0xFF338CED), Icons.check_circle),
    Health.onTrack: HealthStyle(Color(0xFF0AAC23), Icons.check_circle_outline),
    Health.atRisk: HealthStyle(Color(0xFFFBB315), Icons.warning_amber_rounded),
    Health.offTrack: HealthStyle(Color(0xFFDC3C3D), Icons.report_outlined),
    Health.cancelled: HealthStyle(Color(0xFF6B6B80), Icons.block),
  };

  static HealthStyle of(Health health) => _styles[health]!;
}

String healthLabel(AppLocalizations l10n, Health health) => switch (health) {
      Health.completed => l10n.healthCompleted,
      Health.onTrack => l10n.healthOnTrack,
      Health.atRisk => l10n.healthAtRisk,
      Health.offTrack => l10n.healthOffTrack,
      Health.cancelled => l10n.healthCancelled,
    };

class HealthBadge extends StatelessWidget {
  const HealthBadge(this.health, {super.key});

  final Health health;

  @override
  Widget build(BuildContext context) {
    final style = HealthStyle.of(health);
    final label = healthLabel(AppLocalizations.of(context), health);

    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
      decoration: BoxDecoration(
        color: style.color.withValues(alpha: 0.16),
        border: Border.all(color: style.color.withValues(alpha: 0.45)),
        borderRadius: BorderRadius.circular(999),
      ),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          Icon(style.icon, size: 13, color: style.color),
          const SizedBox(width: 4),
          Text(label, style: const TextStyle(fontSize: 12, fontWeight: FontWeight.w600)),
        ],
      ),
    );
  }
}
