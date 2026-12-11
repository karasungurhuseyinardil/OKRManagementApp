import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/access.dart';
import '../../core/auth/session.dart';
import '../../core/theme.dart';
import '../../core/widgets.dart';
import '../../l10n/app_localizations.dart';
import 'admin_models.dart';
import 'admin_repository.dart';

String moduleLabel(AppLocalizations l10n, String module) => switch (module) {
      'Users' => l10n.adminUsers,
      'Roles' => l10n.adminRoles,
      'Departments' => l10n.adminDepartments,
      'CompanyOKRs' => l10n.navCompanyOkrs,
      'TeamOKRs' => l10n.moduleTeamOkrs,
      'Periods' => l10n.adminPeriods,
      'AuditLogs' => l10n.adminAuditLog,
      'OrganizationTree' => l10n.navOrgTree,
      'Reports' => l10n.navReports,
      _ => module,
    };

String actionLabel(AppLocalizations l10n, String action) => switch (action) {
      'View' => l10n.actionView,
      'Add' => l10n.actionAdd,
      'Edit' => l10n.actionEdit,
      'Delete' => l10n.actionDelete,
      _ => action,
    };

class RolesTab extends ConsumerWidget {
  const RolesTab({super.key, required this.session});

  final Session session;

  Future<void> _edit(BuildContext context, WidgetRef ref, [Role? role]) async {
    final saved = await Navigator.of(context).push<bool>(MaterialPageRoute(
      fullscreenDialog: true,
      builder: (_) => _RoleEditor(role: role),
    ));
    if (saved == true) ref.invalidate(rolesProvider);
  }

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final canEdit = canChangeShared(session, 'Roles.Edit');
    final canDelete = canChangeShared(session, 'Roles.Delete');

    Future<void> delete(Role role) async {
      final sure = await confirmAction(context, title: l10n.deleteConfirmTitle, body: role.name, action: l10n.delete);
      if (!sure || !context.mounted) return;
      final done = await runAction(context, () => ref.read(adminRepositoryProvider).deleteRole(role.id));
      if (done) ref.invalidate(rolesProvider);
    }

    return Scaffold(
      floatingActionButton: canChangeShared(session, 'Roles.Add')
          ? FloatingActionButton(tooltip: l10n.addRole, onPressed: () => _edit(context, ref), child: const Icon(Icons.add))
          : null,
      body: asyncList(
        value: ref.watch(rolesProvider),
        onRefresh: () => quietly(ref.refresh(rolesProvider.future)),
        onRetry: () => ref.invalidate(rolesProvider),
        padding: const EdgeInsets.fromLTRB(16, 12, 16, 96),
        empty: EmptyView(icon: Icons.shield_outlined, text: l10n.rolesEmpty),
        item: (role) {
          final locked = role.name.toLowerCase() == 'admin';
          return Card(
            child: ListTile(
              leading: Icon(locked ? Icons.admin_panel_settings : Icons.shield_outlined, color: AppColors.primary),
              title: Text(role.name),
              subtitle: Text(locked ? l10n.roleAllPermissions : l10n.permissionCount(role.permissions.length),
                  style: const TextStyle(color: AppColors.textTertiary)),
              onTap: canEdit && !locked ? () => _edit(context, ref, role) : null,
              trailing: canDelete && !locked
                  ? IconButton(
                      tooltip: l10n.delete,
                      icon: const Icon(Icons.delete_outline),
                      onPressed: () => delete(role),
                    )
                  : null,
            ),
          );
        },
      ),
    );
  }
}

class _RoleEditor extends ConsumerStatefulWidget {
  const _RoleEditor({this.role});

  final Role? role;

  @override
  ConsumerState<_RoleEditor> createState() => _RoleEditorState();
}

class _RoleEditorState extends ConsumerState<_RoleEditor> {
  final _form = GlobalKey<FormState>();
  late final _name = TextEditingController(text: widget.role?.name ?? '');
  late final Set<String> _permissions = {...?widget.role?.permissions};
  bool _busy = false;

  @override
  void dispose() {
    _name.dispose();
    super.dispose();
  }

  Future<void> _save() async {
    if (!_form.currentState!.validate()) return;
    setState(() => _busy = true);
    final done = await runAction(
      context,
      () => ref
          .read(adminRepositoryProvider)
          .saveRole(id: widget.role?.id, name: _name.text.trim(), permissions: _permissions),
    );
    if (!mounted) return;
    setState(() => _busy = false);
    if (done) Navigator.pop(context, true);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);

    return Scaffold(
      appBar: AppBar(
        title: Text(widget.role == null ? l10n.addRole : l10n.editRole),
        actions: [
          TextButton(onPressed: _busy ? null : _save, child: Text(l10n.save)),
        ],
      ),
      body: Form(
        key: _form,
        child: ListView(
          padding: const EdgeInsets.fromLTRB(16, 8, 16, 32),
          children: [
            TextFormField(
              controller: _name,
              decoration: InputDecoration(labelText: l10n.name),
              validator: (value) => (value ?? '').trim().length < 2 ? l10n.nameTooShort : null,
            ),
            const SizedBox(height: 20),
            for (final MapEntry(key: module, value: actions) in permissionModules.entries)
              Card(
                margin: const EdgeInsets.only(bottom: 10),
                child: Padding(
                  padding: const EdgeInsets.fromLTRB(14, 10, 14, 6),
                  child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
                    Text(moduleLabel(l10n, module), style: const TextStyle(fontWeight: FontWeight.w600)),
                    Wrap(spacing: 8, children: [
                      for (final action in actions)
                        FilterChip(
                          label: Text(actionLabel(l10n, action)),
                          selected: _permissions.contains('$module.$action'),
                          onSelected: (on) => setState(() {
                            final permission = '$module.$action';
                            on ? _permissions.add(permission) : _permissions.remove(permission);
                            // Every action on a module starts with seeing it.
                            if (on && action != 'View') _permissions.add('$module.View');
                            if (!on && action == 'View') _permissions.removeWhere((p) => p.startsWith('$module.'));
                          }),
                        ),
                    ]),
                  ]),
                ),
              ),
          ],
        ),
      ),
    );
  }
}
