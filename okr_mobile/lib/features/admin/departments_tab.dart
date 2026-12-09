import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/auth/session.dart';
import '../../core/theme.dart';
import '../../core/widgets.dart';
import '../../l10n/app_localizations.dart';
import 'admin_models.dart';
import 'admin_repository.dart';

class DepartmentsTab extends ConsumerWidget {
  const DepartmentsTab({super.key, required this.session});

  final Session session;

  Future<void> _edit(BuildContext context, WidgetRef ref, [Department? department]) async {
    final l10n = AppLocalizations.of(context);
    final name = TextEditingController(text: department?.name ?? '');
    final form = GlobalKey<FormState>();

    final value = await showDialog<String>(
      context: context,
      builder: (context) => AlertDialog(
        title: Text(department == null ? l10n.addDepartment : l10n.editDepartment),
        content: Form(
          key: form,
          child: TextFormField(
            controller: name,
            autofocus: true,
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
    if (value == null || !context.mounted) return;

    final done = await runAction(
      context,
      () => ref.read(adminRepositoryProvider).saveDepartment(id: department?.id, name: value),
    );
    if (done) ref.invalidate(departmentsProvider);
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
