import 'package:flutter/material.dart';

import '../../../core/format.dart';
import '../../../core/theme.dart';
import '../../../l10n/app_localizations.dart';
import '../dashboard_models.dart';
import 'health_style.dart';
import 'section_card.dart';

/// Key results that need a look: either furthest behind the calendar, or
/// falling due. Same rows as the web list.
class AttentionList extends StatelessWidget {
  const AttentionList({super.key, required this.items, required this.emptyText, required this.language});

  final List<AttentionItem> items;
  final String emptyText;
  final String language;

  @override
  Widget build(BuildContext context) {
    if (items.isEmpty) {
      return EmptyNote(emptyText);
    }

    return Column(
      children: [
        for (var i = 0; i < items.length; i++) ...[
          if (i > 0) const SizedBox(height: 8),
          _AttentionRow(item: items[i], language: language),
        ],
      ],
    );
  }
}

class _AttentionRow extends StatelessWidget {
  const _AttentionRow({required this.item, required this.language});

  final AttentionItem item;
  final String language;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final overdue = item.daysLeft < 0;
    final due = overdue
        ? l10n.overdue(-item.daysLeft)
        : item.daysLeft == 0
            ? l10n.dueToday
            : l10n.daysLeft(item.daysLeft);

    return Container(
      padding: const EdgeInsets.all(12),
      decoration: BoxDecoration(
        color: const Color(0x08FFFFFF),
        border: Border.all(color: AppColors.border),
        borderRadius: BorderRadius.circular(10),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Expanded(
                child: Text(item.title,
                    maxLines: 2,
                    overflow: TextOverflow.ellipsis,
                    style: const TextStyle(fontWeight: FontWeight.w500)),
              ),
              const SizedBox(width: 8),
              HealthBadge(item.health),
            ],
          ),
          const SizedBox(height: 4),
          Text('${item.objectiveTitle} · ${l10n.owner(item.ownerName)}',
              maxLines: 1,
              overflow: TextOverflow.ellipsis,
              style: const TextStyle(fontSize: 12, color: AppColors.textTertiary)),
          const SizedBox(height: 8),
          Row(
            children: [
              Expanded(
                child: Text(
                  l10n.progressOf(formatPercent(item.progress, language), formatPercent(item.expected, language)),
                  style: const TextStyle(
                      fontSize: 12, color: AppColors.textSecondary, fontFeatures: [FontFeature.tabularFigures()]),
                ),
              ),
              Text(
                due,
                style: TextStyle(
                  fontSize: 12,
                  color: overdue ? AppColors.danger : AppColors.textSecondary,
                  fontWeight: overdue ? FontWeight.w600 : FontWeight.normal,
                ),
              ),
            ],
          ),
        ],
      ),
    );
  }
}
