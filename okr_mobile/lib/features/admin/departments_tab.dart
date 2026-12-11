import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/auth/session.dart';
import '../../core/theme.dart';
import '../../core/widgets.dart';
import '../../l10n/app_localizations.dart';
import 'admin_models.dart';
import 'admin_repository.dart';
import 'user_picker.dart';

class DepartmentsTab extends ConsumerWidget {
  const DepartmentsTab({super.key, required this.session});

  final Session session;

  /// Choosing the manager searches the users, which takes Users.View too.
  bool get _canPickManager => session.can('Departments.Edit') && session.can('Users.View');

  Future<void> _edit(BuildContext context, WidgetRef ref, [Department? department]) async {
    final saved = await showModalBottomSheet<bool>(
      context: context,
      isScrollControlled: true,
      showDragHandle: true,
      builder: (_) => _DepartmentForm(department: department, canPickManager: _canPickManager),
    );
    if (saved == true) ref.invalidate(departmentsProvider);
  }

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final canEdit = session.can('Departments.Edit');
    final canDelete = session.can('Departments.Delete');

    Future<void> delete(Department department) async {
      final sure =
          await confirmAction(context, title: l10n.deleteConfirmTitle, body: department.name, action: l10n.delete);
      if (!sure || !context.mounted) return;
      final done = await runAction(context, () => ref.read(adminRepositoryProvider).deleteDepartment(department.id));
      if (done) ref.invalidate(departmentsProvider);
    }

    return Scaffold(
      floatingActionButton: session.can('Departments.Add')
          ? FloatingActionButton(
              tooltip: l10n.addDepartment, onPressed: () => _edit(context, ref), child: const Icon(Icons.add))
          : null,
      body: asyncList(
        value: ref.watch(departmentsProvider),
        onRefresh: () => quietly(ref.refresh(departmentsProvider.future)),
        onRetry: () => ref.invalidate(departmentsProvider),
        padding: const EdgeInsets.fromLTRB(16, 12, 16, 96),
        empty: EmptyView(icon: Icons.apartment, text: l10n.departmentsEmpty),
        item: (department) => Card(
          child: ListTile(
            leading: const Icon(Icons.apartment, color: AppColors.primary),
            title: Text(department.name),
            subtitle: Row(children: [
              const Icon(Icons.person_outline, size: 14, color: AppColors.textTertiary),
              const SizedBox(width: 4),
              Expanded(
                child: Text(
                  department.managerName ?? l10n.departmentManagerNone,
                  overflow: TextOverflow.ellipsis,
                  style: TextStyle(
                    fontSize: 12,
                    color: department.managerName == null ? AppColors.textMuted : AppColors.textTertiary,
                  ),
                ),
              ),
            ]),
            onTap: canEdit ? () => _edit(context, ref, department) : null,
            trailing: canDelete
                ? IconButton(
                    tooltip: l10n.delete,
                    icon: const Icon(Icons.delete_outline),
                    onPressed: () => delete(department),
                  )
                : null,
          ),
        ),
      ),
    );
  }
}

/// A department's name and, once it exists, who runs it.
class _DepartmentForm extends ConsumerStatefulWidget {
  const _DepartmentForm({this.department, required this.canPickManager});

  final Department? department;
  final bool canPickManager;

  @override
  ConsumerState<_DepartmentForm> createState() => _DepartmentFormState();
}

class _DepartmentFormState extends ConsumerState<_DepartmentForm> {
  final _form = GlobalKey<FormState>();
  late final _name = TextEditingController(text: widget.department?.name ?? '');
  late PickedUser? _manager = widget.department?.managerId == null
      ? null
      : (id: widget.department!.managerId!, name: widget.department!.managerName ?? '');
  bool _busy = false;

  @override
  void dispose() {
    _name.dispose();
    super.dispose();
  }

  Future<void> _pickManager() async {
    final l10n = AppLocalizations.of(context);
    final picked = await UserPicker.show(context,
        title: l10n.departmentManager, clearLabel: l10n.departmentManagerNone, activeOnly: true);
    if (picked != null) setState(() => _manager = picked.id == 0 ? null : picked);
  }

  Future<void> _save() async {
    if (!_form.currentState!.validate()) return;
    setState(() => _busy = true);

    final repository = ref.read(adminRepositoryProvider);
    final existing = widget.department;
    final name = _name.text.trim();

    final done = await runAction(context, () async {
      if (existing == null) {
        return repository.saveDepartment(name: name);
      }

      String? message;
      if (name != existing.name) {
        message = await repository.saveDepartment(id: existing.id, name: name);
      }
      if (widget.canPickManager && _manager?.id != existing.managerId) {
        // Says when the person still needs the Manager role to set objectives.
        message = await repository.setDepartmentManager(existing.id, _manager?.id);
      }
      return message;
    });

    if (!mounted) return;
    setState(() => _busy = false);
    if (done) Navigator.pop(context, true);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final existing = widget.department;

    return SheetForm(
      formKey: _form,
      title: existing == null ? l10n.addDepartment : l10n.editDepartment,
      busy: _busy,
      onSave: _save,
      children: [
        TextFormField(
          controller: _name,
          autofocus: existing == null,
          decoration: InputDecoration(labelText: l10n.name),
          validator: (value) => (value ?? '').trim().isEmpty ? l10n.fieldRequired : null,
        ),
        if (existing != null && widget.canPickManager) ...[
          const SizedBox(height: 12),
          InkWell(
            borderRadius: BorderRadius.circular(10),
            onTap: _pickManager,
            child: InputDecorator(
              decoration: InputDecoration(
                labelText: l10n.departmentManager,
                helperText: l10n.departmentManagerHint,
                helperMaxLines: 3,
                suffixIcon: _manager == null
                    ? const Icon(Icons.search)
                    : IconButton(
                        tooltip: l10n.departmentManagerNone,
                        icon: const Icon(Icons.close),
                        onPressed: () => setState(() => _manager = null),
                      ),
              ),
              child: Text(_manager?.name ?? l10n.departmentManagerNone,
                  style: TextStyle(color: _manager == null ? AppColors.textTertiary : AppColors.textPrimary)),
            ),
          ),
        ],
      ],
    );
  }
}
