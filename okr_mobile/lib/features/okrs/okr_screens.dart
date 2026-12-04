import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/auth/auth_controller.dart';
import '../../l10n/app_localizations.dart';
import '../shell/account_menu.dart';
import 'okr_list_view.dart';

class MyOkrsScreen extends ConsumerWidget {
  const MyOkrsScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final auth = ref.watch(authProvider);
    if (auth is! SignedIn) return const SizedBox.shrink();

    return Scaffold(
      appBar: AppBar(title: Text(AppLocalizations.of(context).navOkrs), actions: const [AccountMenu()]),
      body: OkrListView(userId: auth.session.userId, canEdit: true),
    );
  }
}

/// A team member's objectives. Progress entry follows the same permission
/// the API checks for changing someone else's key results.
class TeamMemberOkrsScreen extends ConsumerWidget {
  const TeamMemberOkrsScreen({super.key, required this.userId, required this.name});

  final int userId;
  final String name;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final auth = ref.watch(authProvider);
    if (auth is! SignedIn) return const SizedBox.shrink();

    return Scaffold(
      appBar: AppBar(title: Text(name)),
      body: OkrListView(userId: userId, canEdit: auth.session.can('TeamOKRs.Edit')),
    );
  }
}
