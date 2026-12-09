import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../core/api/api_exception.dart';
import '../../core/api/json.dart';
import '../../core/auth/auth_controller.dart';
import '../../core/theme.dart';
import '../../core/widgets.dart';
import '../../l10n/app_localizations.dart';
import '../../routes.dart';

class OrgPerson {
  const OrgPerson({required this.id, required this.name, required this.department, required this.roles});

  final int id;
  final String name;
  final String? department;
  final List<String> roles;

  factory OrgPerson.fromJson(Map<String, dynamic> json) {
    final department = asText(json['departmentName']);
    return OrgPerson(
      id: asInt(json['id']),
      name: '${asText(json['firstName'])} ${asText(json['lastName'])}'.trim(),
      department: department.isEmpty ? null : department,
      roles: (json['roles'] is List ? json['roles'] as List : const []).map((r) => r.toString()).toList(),
    );
  }
}

/// Who reports to a person, fetched when their branch is first opened.
final reportsOfProvider = FutureProvider.autoDispose.family<List<OrgPerson>, int>((ref, userId) async {
  try {
    final response = await ref.watch(apiDioProvider).get<dynamic>('User/subordinates/$userId');
    return asList(unwrap(response.data)).map(OrgPerson.fromJson).toList();
  } catch (error) {
    throw ApiException.from(error);
  }
});

/// The reporting line below the signed-in user, as the web draws it: each
/// branch loads when opened, so a large company is not fetched in one go.
class OrgTreeScreen extends ConsumerWidget {
  const OrgTreeScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final auth = ref.watch(authProvider);
    if (auth is! SignedIn) return const SizedBox.shrink();
    final me = auth.session;

    return Scaffold(
      appBar: AppBar(title: Text(l10n.navOrgTree)),
      body: RefreshIndicator(
        onRefresh: () async => ref.invalidate(reportsOfProvider),
        child: ListView(
          padding: const EdgeInsets.fromLTRB(12, 8, 12, 32),
          physics: const AlwaysScrollableScrollPhysics(),
          children: [
            Card(
              child: ListTile(
                leading: _Avatar(me.displayName, highlight: true),
                title: Text(me.displayName, style: const TextStyle(fontWeight: FontWeight.w600)),
                subtitle: Text(l10n.orgYou, style: const TextStyle(color: AppColors.textTertiary)),
              ),
            ),
            _Branch(userId: me.userId, depth: 0),
          ],
        ),
      ),
    );
  }
}

class _Branch extends ConsumerWidget {
  const _Branch({required this.userId, required this.depth});

  final int userId;
  final int depth;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final indent = EdgeInsets.only(left: 16.0 + (depth > 4 ? 4 : depth) * 4);

    return switch (ref.watch(reportsOfProvider(userId))) {
      AsyncData(:final value) when value.isEmpty => Padding(
          padding: indent.add(const EdgeInsets.symmetric(vertical: 10)),
          child: Text(l10n.orgNoReports, style: const TextStyle(fontSize: 13, color: AppColors.textMuted)),
        ),
      AsyncData(:final value) => Padding(
          padding: indent,
          child: Container(
            decoration: const BoxDecoration(border: Border(left: BorderSide(color: AppColors.border, width: 2))),
            child: Column(children: [for (final person in value) _Node(person: person, depth: depth + 1)]),
          ),
        ),
      AsyncError(:final error) => ErrorView(error: error, onRetry: () => ref.invalidate(reportsOfProvider(userId))),
      _ => const Padding(padding: EdgeInsets.all(16), child: Center(child: CircularProgressIndicator())),
    };
  }
}

class _Node extends StatelessWidget {
  const _Node({required this.person, required this.depth});

  final OrgPerson person;
  final int depth;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final details = [?person.department, ...person.roles].join(' · ');

    return ExpansionTile(
      shape: const Border(),
      collapsedShape: const Border(),
      tilePadding: const EdgeInsets.only(left: 8, right: 4),
      leading: _Avatar(person.name),
      title: Text(person.name),
      subtitle: details.isEmpty
          ? null
          : Text(details, style: const TextStyle(fontSize: 12, color: AppColors.textTertiary)),
      trailing: Row(mainAxisSize: MainAxisSize.min, children: [
        IconButton(
          tooltip: l10n.orgOpenOkrs,
          icon: const Icon(Icons.flag_outlined, size: 20),
          onPressed: () => context.push(Routes.teamMember(person.id, person.name)),
        ),
        const Icon(Icons.expand_more, color: AppColors.textMuted),
      ]),
      // Built only when opened, so the reports load on demand.
      children: [_Branch(userId: person.id, depth: depth)],
    );
  }
}

class _Avatar extends StatelessWidget {
  const _Avatar(this.name, {this.highlight = false});

  final String name;
  final bool highlight;

  @override
  Widget build(BuildContext context) => CircleAvatar(
        radius: 18,
        backgroundColor: highlight ? AppColors.primary : AppColors.primaryStrong.withValues(alpha: 0.6),
        foregroundColor: Colors.white,
        child: Text(name.isEmpty ? '?' : name[0].toUpperCase()),
      );
}
