import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/format.dart';
import '../../core/language.dart';
import '../../core/theme.dart';
import '../../core/widgets.dart';
import '../../l10n/app_localizations.dart';
import 'admin_models.dart';
import 'admin_repository.dart';
import 'paged_search_list.dart';

/// Who changed what, newest first. The summaries come localized from the API.
class AuditTab extends ConsumerWidget {
  const AuditTab({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final language = ref.watch(languageProvider);

    return PagedSearchList<AuditEntry>(
      load: (search, page) => ref.read(adminRepositoryProvider).auditLog(search: search, page: page),
      empty: EmptyView(icon: Icons.history, text: l10n.auditEmpty),
      item: (entry) => Card(
        child: Padding(
          padding: const EdgeInsets.all(14),
          child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
            Text(entry.summary, style: const TextStyle(fontSize: 14)),
            const SizedBox(height: 6),
            Text(
              '${entry.actor ?? l10n.auditSystem} · ${formatDateTime(entry.date, language)}',
              style: const TextStyle(fontSize: 12, color: AppColors.textMuted),
            ),
          ]),
        ),
      ),
    );
  }
}
