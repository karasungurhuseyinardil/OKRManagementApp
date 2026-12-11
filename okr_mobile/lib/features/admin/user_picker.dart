import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/theme.dart';
import '../../core/widgets.dart';
import '../../l10n/app_localizations.dart';
import 'admin_models.dart';
import 'admin_repository.dart';
import 'paged_search_list.dart';

/// Someone picked from a [UserPicker]. An id of 0 means "nobody".
typedef PickedUser = ({int id, String name});

/// Finds a person by name in the company's users, a page at a time, since a
/// company may have hundreds. Returns id 0 when [clearLabel] is chosen.
class UserPicker extends ConsumerWidget {
  const UserPicker({super.key, required this.title, required this.clearLabel, this.excludeId, this.activeOnly = false});

  final String title;
  final String clearLabel;

  /// Shown but not offered, such as the user being edited.
  final int? excludeId;

  /// Offer only people who can still sign in.
  final bool activeOnly;

  static Future<PickedUser?> show(
    BuildContext context, {
    required String title,
    required String clearLabel,
    int? excludeId,
    bool activeOnly = false,
  }) =>
      showDialog<PickedUser>(
        context: context,
        builder: (_) => UserPicker(title: title, clearLabel: clearLabel, excludeId: excludeId, activeOnly: activeOnly),
      );

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final size = MediaQuery.sizeOf(context);

    return Dialog(
      insetPadding: const EdgeInsets.symmetric(horizontal: 16, vertical: 48),
      child: SizedBox(
        width: size.width,
        height: size.height * 0.7,
        child: Column(children: [
          Padding(
            padding: const EdgeInsets.fromLTRB(20, 16, 8, 0),
            child: Row(children: [
              Expanded(child: Text(title, style: const TextStyle(fontSize: 17, fontWeight: FontWeight.w700))),
              TextButton(onPressed: () => Navigator.pop(context, (id: 0, name: '')), child: Text(clearLabel)),
            ]),
          ),
          Expanded(
            child: PagedSearchList<AdminUser>(
              load: (search, page) => ref.read(adminRepositoryProvider).users(search: search, page: page),
              empty: EmptyView(icon: Icons.person_search, text: l10n.usersEmpty),
              item: (user) => Card(
                child: ListTile(
                  enabled: user.id != excludeId && (!activeOnly || user.isActive),
                  title: Text(user.name),
                  subtitle: Text(user.departmentName, style: const TextStyle(color: AppColors.textTertiary)),
                  onTap: () => Navigator.pop(context, (id: user.id, name: user.name)),
                ),
              ),
            ),
          ),
        ]),
      ),
    );
  }
}
