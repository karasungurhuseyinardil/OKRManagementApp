import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/access.dart';
import '../../core/auth/session.dart';
import '../../core/theme.dart';
import '../../core/widgets.dart';
import '../../l10n/app_localizations.dart';
import 'admin_models.dart';
import 'admin_repository.dart';
import 'paged_search_list.dart';

/// The plain user role, which anyone allowed to add users may hand out.
const _userRoleId = 3;

class UsersTab extends ConsumerStatefulWidget {
  const UsersTab({super.key, required this.session});

  final Session session;

  @override
  ConsumerState<UsersTab> createState() => _UsersTabState();
}

class _UsersTabState extends ConsumerState<UsersTab> {
  final _list = PagedListController();

  @override
  void dispose() {
    _list.dispose();
    super.dispose();
  }

  Session get _session => widget.session;

  Future<void> _edit([AdminUser? user]) async {
    final saved = await showModalBottomSheet<bool>(
      context: context,
      isScrollControlled: true,
      showDragHandle: true,
      builder: (_) => _UserForm(user: user, canGrantRoles: canGrantRoles(_session)),
    );
    if (saved == true) _list.reload();
  }

  Future<void> _toggleActive(AdminUser user) async {
    final done = await runAction(
      context,
      () => ref.read(adminRepositoryProvider).updateUser(user.id, isActive: !user.isActive),
    );
    if (done) _list.reload();
  }

  Future<void> _resetPassword(AdminUser user) async {
    final l10n = AppLocalizations.of(context);
    final sure = await confirmAction(context,
        title: l10n.resetPasswordConfirm, body: l10n.resetPasswordBody(user.name), action: l10n.resetPassword);
    if (!sure || !mounted) return;

    try {
      final temporary = await ref.read(adminRepositoryProvider).resetPassword(user.id);
      if (!mounted) return;
      await showDialog<void>(
        context: context,
        builder: (context) => AlertDialog(
          title: Text(l10n.temporaryPassword),
          content: Column(mainAxisSize: MainAxisSize.min, crossAxisAlignment: CrossAxisAlignment.start, children: [
            Text(l10n.temporaryPasswordNote(user.name), style: const TextStyle(color: AppColors.textSecondary)),
            const SizedBox(height: 16),
            SelectableText(temporary,
                style: const TextStyle(fontSize: 18, fontWeight: FontWeight.w700, fontFamily: 'monospace')),
          ]),
          actions: [
            TextButton(
              onPressed: () {
                Clipboard.setData(ClipboardData(text: temporary));
                showMessage(context, l10n.copied);
              },
              child: Text(l10n.copy),
            ),
            TextButton(onPressed: () => Navigator.pop(context), child: Text(l10n.close)),
          ],
        ),
      );
    } catch (error) {
      if (mounted) showMessage(context, apiErrorText(l10n, error));
    }
  }

  Future<void> _delete(AdminUser user) async {
    final l10n = AppLocalizations.of(context);
    final sure = await confirmAction(context, title: l10n.deleteConfirmTitle, body: user.name, action: l10n.delete);
    if (!sure || !mounted) return;
    final done = await runAction(context, () => ref.read(adminRepositoryProvider).deleteUser(user.id));
    if (done) _list.reload();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final canEdit = _session.can('Users.Edit');
    final canDelete = _session.can('Users.Delete');

    return Scaffold(
      floatingActionButton: _session.can('Users.Add')
          ? FloatingActionButton(tooltip: l10n.addUser, onPressed: _edit, child: const Icon(Icons.person_add_alt))
          : null,
      body: PagedSearchList<AdminUser>(
        controller: _list,
        bottomPadding: 96,
        load: (search, page) => ref.read(adminRepositoryProvider).users(search: search, page: page),
        empty: EmptyView(icon: Icons.people_outline, text: l10n.usersEmpty),
        item: (user) {
          final self = user.id == _session.userId;
          return Card(
            child: Padding(
              padding: const EdgeInsets.fromLTRB(14, 10, 4, 12),
              child: Row(crossAxisAlignment: CrossAxisAlignment.start, children: [
                Padding(
                  padding: const EdgeInsets.only(top: 4),
                  child: CircleAvatar(
                    backgroundColor: user.isActive ? AppColors.primaryStrong : AppColors.surfaceRaised,
                    foregroundColor: Colors.white,
                    child: Text(user.name.isEmpty ? '?' : user.name[0].toUpperCase()),
                  ),
                ),
                const SizedBox(width: 12),
                Expanded(
                  child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
                    Text(user.name, style: const TextStyle(fontWeight: FontWeight.w600)),
                    Text(user.email, style: const TextStyle(fontSize: 12, color: AppColors.textTertiary)),
                    const SizedBox(height: 4),
                    Text(
                      [user.departmentName, l10n.managerOf(user.managerName ?? l10n.noManager)].join(' · '),
                      style: const TextStyle(fontSize: 12, color: AppColors.textMuted),
                    ),
                    const SizedBox(height: 6),
                    Wrap(spacing: 6, runSpacing: 4, children: [
                      for (final role in user.roles) Tag(text: role),
                      if (!user.isActive) Tag(text: l10n.inactive, color: AppColors.danger),
                    ]),
                  ]),
                ),
                if (canEdit || (canDelete && !self && !user.isAdmin))
                  PopupMenuButton<String>(
                    onSelected: (value) => switch (value) {
                      'edit' => _edit(user),
                      'active' => _toggleActive(user),
                      'reset' => _resetPassword(user),
                      _ => _delete(user),
                    },
                    itemBuilder: (_) => [
                      if (canEdit) PopupMenuItem(value: 'edit', child: Text(l10n.edit)),
                      if (canEdit && !self)
                        PopupMenuItem(value: 'active', child: Text(user.isActive ? l10n.deactivate : l10n.activate)),
                      if (canEdit) PopupMenuItem(value: 'reset', child: Text(l10n.resetPassword)),
                      if (canDelete && !self && !user.isAdmin)
                        PopupMenuItem(value: 'delete', child: Text(l10n.delete)),
                    ],
                  ),
              ]),
            ),
          );
        },
      ),
    );
  }
}

class _UserForm extends ConsumerStatefulWidget {
  const _UserForm({this.user, required this.canGrantRoles});

  final AdminUser? user;
  final bool canGrantRoles;

  @override
  ConsumerState<_UserForm> createState() => _UserFormState();
}

class _UserFormState extends ConsumerState<_UserForm> {
  final _form = GlobalKey<FormState>();
  late final _first = TextEditingController(text: widget.user?.firstName ?? '');
  late final _last = TextEditingController(text: widget.user?.lastName ?? '');
  late final _email = TextEditingController(text: widget.user?.email ?? '');
  final _password = TextEditingController();
  late int? _departmentId = widget.user?.departmentId;
  late ({int id, String name})? _manager = widget.user?.managerId == null
      ? null
      : (id: widget.user!.managerId!, name: widget.user!.managerName ?? '');
  int? _roleId;
  int? _initialRoleId;
  bool _busy = false;

  @override
  void dispose() {
    _first.dispose();
    _last.dispose();
    _email.dispose();
    _password.dispose();
    super.dispose();
  }

  Future<void> _pickManager() async {
    final picked = await showDialog<({int id, String name})>(
      context: context,
      builder: (_) => _ManagerPicker(excludeId: widget.user?.id),
    );
    if (picked != null) setState(() => _manager = picked.id == 0 ? null : picked);
  }

  Future<void> _save() async {
    if (!_form.currentState!.validate()) return;
    setState(() => _busy = true);

    final repository = ref.read(adminRepositoryProvider);
    final existing = widget.user;

    final done = await runAction(context, () {
      if (existing == null) {
        return repository.createUser(
          firstName: _first.text.trim(),
          lastName: _last.text.trim(),
          email: _email.text.trim(),
          password: _password.text,
          departmentId: _departmentId,
          managerId: _manager?.id,
          roleId: widget.canGrantRoles ? (_roleId ?? _userRoleId) : _userRoleId,
        );
      }

      String? changed(TextEditingController field, String before) =>
          field.text.trim() == before ? null : field.text.trim();

      return repository.updateUser(
        existing.id,
        firstName: changed(_first, existing.firstName),
        lastName: changed(_last, existing.lastName),
        email: changed(_email, existing.email),
        departmentId: _departmentId == existing.departmentId ? null : _departmentId,
        // Sent only when it changed; 0 takes the manager away.
        managerId: _manager?.id == existing.managerId ? null : (_manager?.id ?? 0),
        roleId: widget.canGrantRoles && _roleId != _initialRoleId ? _roleId : null,
      );
    });

    if (!mounted) return;
    setState(() => _busy = false);
    if (done) Navigator.pop(context, true);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final existing = widget.user;
    final departments = ref.watch(departmentsProvider).value ?? const <Department>[];
    final roles = widget.canGrantRoles ? ref.watch(rolesProvider).value ?? const <Role>[] : const <Role>[];

    if (_initialRoleId == null && roles.isNotEmpty) {
      final current = existing == null
          ? roles.where((r) => r.id == _userRoleId).firstOrNull
          : roles.where((r) => existing.roles.contains(r.name)).firstOrNull;
      _initialRoleId = existing == null ? null : current?.id;
      _roleId = current?.id;
    }

    String? required(String? value) => (value ?? '').trim().isEmpty ? l10n.fieldRequired : null;

    return SheetForm(
      formKey: _form,
      title: existing == null ? l10n.addUser : l10n.editUser,
      busy: _busy,
      onSave: _save,
      children: [
        Row(children: [
          Expanded(
            child: TextFormField(
                controller: _first,
                decoration: InputDecoration(labelText: l10n.firstName),
                textCapitalization: TextCapitalization.words,
                validator: required),
          ),
          const SizedBox(width: 12),
          Expanded(
            child: TextFormField(
                controller: _last,
                decoration: InputDecoration(labelText: l10n.lastName),
                textCapitalization: TextCapitalization.words,
                validator: required),
          ),
        ]),
        const SizedBox(height: 12),
        TextFormField(
          controller: _email,
          decoration: InputDecoration(labelText: l10n.email),
          keyboardType: TextInputType.emailAddress,
          validator: (value) {
            final text = value?.trim() ?? '';
            if (text.isEmpty) return l10n.fieldRequired;
            if (!text.contains('@')) return l10n.emailInvalid;
            return null;
          },
        ),
        if (existing == null) ...[
          const SizedBox(height: 12),
          TextFormField(
            controller: _password,
            decoration: InputDecoration(labelText: l10n.password, helperText: l10n.passwordMustChangeNote),
            obscureText: true,
            validator: (value) => (value ?? '').length < 8 ? l10n.passwordTooShort : null,
          ),
        ],
        const SizedBox(height: 12),
        DropdownButtonFormField<int?>(
          initialValue: departments.any((d) => d.id == _departmentId) ? _departmentId : null,
          decoration: InputDecoration(labelText: l10n.department),
          items: [
            if (existing == null) DropdownMenuItem<int?>(value: null, child: Text(l10n.none)),
            for (final department in departments)
              DropdownMenuItem<int?>(value: department.id, child: Text(department.name)),
          ],
          onChanged: (id) => setState(() => _departmentId = id),
        ),
        const SizedBox(height: 12),
        InkWell(
          borderRadius: BorderRadius.circular(10),
          onTap: _pickManager,
          child: InputDecorator(
            decoration: InputDecoration(
              labelText: l10n.manager,
              suffixIcon: _manager == null
                  ? const Icon(Icons.search)
                  : IconButton(
                      tooltip: l10n.noManager,
                      icon: const Icon(Icons.close),
                      onPressed: () => setState(() => _manager = null),
                    ),
            ),
            child: Text(_manager?.name ?? l10n.noManager,
                style: TextStyle(color: _manager == null ? AppColors.textTertiary : AppColors.textPrimary)),
          ),
        ),
        if (widget.canGrantRoles && roles.isNotEmpty) ...[
          const SizedBox(height: 12),
          DropdownButtonFormField<int>(
            initialValue: _roleId,
            decoration: InputDecoration(labelText: l10n.role),
            items: [for (final role in roles) DropdownMenuItem(value: role.id, child: Text(role.name))],
            onChanged: (id) => setState(() => _roleId = id),
          ),
        ],
      ],
    );
  }
}

/// Finds a manager by name. Returns id 0 for "no manager".
class _ManagerPicker extends ConsumerWidget {
  const _ManagerPicker({this.excludeId});

  final int? excludeId;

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
              Expanded(child: Text(l10n.chooseManager, style: const TextStyle(fontSize: 17, fontWeight: FontWeight.w700))),
              TextButton(onPressed: () => Navigator.pop(context, (id: 0, name: '')), child: Text(l10n.noManager)),
            ]),
          ),
          Expanded(
            child: PagedSearchList<AdminUser>(
              load: (search, page) => ref.read(adminRepositoryProvider).users(search: search, page: page),
              empty: EmptyView(icon: Icons.person_search, text: l10n.usersEmpty),
              item: (user) => Card(
                child: ListTile(
                  // Someone cannot report to themselves; the API checks loops too.
                  enabled: user.id != excludeId,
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
