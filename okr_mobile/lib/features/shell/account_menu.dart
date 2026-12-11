import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/auth/auth_controller.dart';
import '../../core/company_scope.dart';
import '../../core/language.dart';
import '../../core/theme.dart';
import '../../l10n/app_localizations.dart';
import '../admin/admin_models.dart';
import '../admin/admin_repository.dart';

/// Language, sign-out and, for an administrator, the company to look at.
class AccountMenu extends ConsumerWidget {
  const AccountMenu({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final auth = ref.watch(authProvider);
    final language = ref.watch(languageProvider);
    final isAdmin = auth is SignedIn && auth.session.isAdmin;

    // Everyone else always works inside their own company.
    final companies = isAdmin ? ref.watch(companiesProvider).value ?? const <Company>[] : const <Company>[];
    final selected = ref.watch(companyScopeProvider);
    if (isAdmin) {
      ref.listen(companiesProvider, (_, next) {
        final list = next.value;
        final current = ref.read(companyScopeProvider);
        // A company that no longer exists is not a view to stay in.
        if (list != null && current != null && !list.any((c) => c.id == current)) {
          ref.read(companyScopeProvider.notifier).set(null);
        }
      });
    }
    final selectedName = companies.where((c) => c.id == selected).firstOrNull?.name ?? l10n.allCompanies;

    return PopupMenuButton<String>(
      icon: const Icon(Icons.account_circle_outlined),
      onSelected: (value) {
        if (value == 'logout') {
          ref.read(authProvider.notifier).logout();
        } else if (value == 'company') {
          _pickCompany(context, ref, companies, selected);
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
        if (companies.length > 1) ...[
          const PopupMenuDivider(),
          PopupMenuItem<String>(
            value: 'company',
            child: Row(children: [
              const Icon(Icons.business_outlined, size: 18),
              const SizedBox(width: 12),
              Expanded(
                child: Column(crossAxisAlignment: CrossAxisAlignment.start, mainAxisSize: MainAxisSize.min, children: [
                  Text(l10n.company, style: const TextStyle(fontSize: 12, color: AppColors.textTertiary)),
                  Text(selectedName, overflow: TextOverflow.ellipsis),
                ]),
              ),
            ]),
          ),
        ],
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

  Future<void> _pickCompany(BuildContext context, WidgetRef ref, List<Company> companies, int? selected) async {
    final l10n = AppLocalizations.of(context);
    // 0 stands for "all companies"; null means the dialog was dismissed.
    final picked = await showDialog<int>(
      context: context,
      builder: (context) => SimpleDialog(
        title: Text(l10n.chooseCompany),
        children: [
          for (final (id, name, active) in [
            (0, l10n.allCompanies, true),
            for (final company in companies) (company.id, company.name, company.isActive),
          ])
            ListTile(
              leading: Icon((selected ?? 0) == id ? Icons.radio_button_checked : Icons.radio_button_unchecked,
                  color: AppColors.primary),
              title: Text(name),
              subtitle: active ? null : Text(l10n.inactive, style: const TextStyle(color: AppColors.danger)),
              onTap: () => Navigator.pop(context, id),
            ),
        ],
      ),
    );
    if (picked != null) await ref.read(companyScopeProvider.notifier).set(picked);
  }
}
