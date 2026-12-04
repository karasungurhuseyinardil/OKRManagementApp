import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/auth/auth_controller.dart';
import '../../core/language.dart';
import '../../core/theme.dart';
import '../../l10n/app_localizations.dart';

/// Language and sign-out, the only account actions this release has.
class AccountMenu extends ConsumerWidget {
  const AccountMenu({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final auth = ref.watch(authProvider);
    final language = ref.watch(languageProvider);

    return PopupMenuButton<String>(
      icon: const Icon(Icons.account_circle_outlined),
      onSelected: (value) {
        if (value == 'logout') {
          ref.read(authProvider.notifier).logout();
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
}
