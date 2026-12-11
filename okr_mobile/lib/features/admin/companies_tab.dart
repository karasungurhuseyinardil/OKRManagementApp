import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/theme.dart';
import '../../core/widgets.dart';
import '../../l10n/app_localizations.dart';
import 'admin_models.dart';
import 'admin_repository.dart';

/// The companies using the system, for the administrator only: each one sees
/// just its own people, departments and OKRs.
class CompaniesTab extends ConsumerWidget {
  const CompaniesTab({super.key});

  /// The company's name, or null when the dialog was dismissed.
  Future<String?> _askName(BuildContext context, {required String title, String initial = ''}) async {
    final l10n = AppLocalizations.of(context);
    final name = TextEditingController(text: initial);
    final form = GlobalKey<FormState>();

    final value = await showDialog<String>(
      context: context,
      builder: (context) => AlertDialog(
        title: Text(title),
        content: Form(
          key: form,
          child: TextFormField(
            controller: name,
            autofocus: true,
            maxLength: 150,
            textCapitalization: TextCapitalization.words,
            decoration: InputDecoration(labelText: l10n.name),
            validator: (value) => (value ?? '').trim().isEmpty ? l10n.fieldRequired : null,
          ),
        ),
        actions: [
          TextButton(onPressed: () => Navigator.pop(context), child: Text(l10n.cancel)),
          TextButton(
            onPressed: () {
              if (form.currentState!.validate()) Navigator.pop(context, name.text.trim());
            },
            child: Text(l10n.save),
          ),
        ],
      ),
    );
    name.dispose();
    return value;
  }

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final repository = ref.read(adminRepositoryProvider);

    Future<void> run(Future<String?> Function() action) async {
      if (await runAction(context, action)) ref.invalidate(companiesProvider);
    }

    Future<void> add() async {
      final name = await _askName(context, title: l10n.addCompany);
      if (name != null && context.mounted) await run(() => repository.createCompany(name));
    }

    Future<void> rename(Company company) async {
      final name = await _askName(context, title: l10n.renameCompany, initial: company.name);
      if (name != null && name != company.name && context.mounted) {
        await run(() => repository.updateCompany(company.id, name: name));
      }
    }

    return Scaffold(
      floatingActionButton:
          FloatingActionButton(tooltip: l10n.addCompany, onPressed: add, child: const Icon(Icons.add_business_outlined)),
      body: asyncList(
        value: ref.watch(companiesProvider),
        onRefresh: () => quietly(ref.refresh(companiesProvider.future)),
        onRetry: () => ref.invalidate(companiesProvider),
        padding: const EdgeInsets.fromLTRB(16, 12, 16, 96),
        header: [
          Padding(
            padding: const EdgeInsets.only(bottom: 12),
            child: Text(l10n.companiesHint, style: const TextStyle(fontSize: 12, color: AppColors.textTertiary)),
          ),
        ],
        empty: EmptyView(icon: Icons.business_outlined, text: l10n.companiesEmpty),
        item: (company) => Card(
          child: ListTile(
            leading: Icon(Icons.business_outlined,
                color: company.isActive ? AppColors.primary : AppColors.textMuted),
            title: Text(company.name),
            subtitle: Padding(
              padding: const EdgeInsets.only(top: 2),
              child: Wrap(spacing: 8, runSpacing: 4, crossAxisAlignment: WrapCrossAlignment.center, children: [
                Text(l10n.companyCounts(company.userCount, company.departmentCount),
                    style: const TextStyle(fontSize: 12, color: AppColors.textTertiary)),
                if (!company.isActive) Tag(text: l10n.inactive, color: AppColors.danger),
              ]),
            ),
            trailing: PopupMenuButton<String>(
              onSelected: (value) => value == 'rename'
                  ? rename(company)
                  : run(() => repository.updateCompany(company.id, isActive: !company.isActive)),
              itemBuilder: (_) => [
                PopupMenuItem(value: 'rename', child: Text(l10n.edit)),
                // The first company holds the administrator's own account.
                if (company.id != Company.defaultId)
                  PopupMenuItem(value: 'active', child: Text(company.isActive ? l10n.deactivate : l10n.activate)),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
