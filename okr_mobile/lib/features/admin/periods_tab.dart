import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/access.dart';
import '../../core/auth/session.dart';
import '../../core/format.dart';
import '../../core/language.dart';
import '../../core/theme.dart';
import '../../core/widgets.dart';
import '../../l10n/app_localizations.dart';
import '../okrs/okr_models.dart';
import '../okrs/okr_providers.dart';
import 'admin_repository.dart';

class PeriodsTab extends ConsumerWidget {
  const PeriodsTab({super.key, required this.session});

  final Session session;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final language = ref.watch(languageProvider);
    final canEdit = canChangeShared(session, 'Periods.Edit');
    final canDelete = canChangeShared(session, 'Periods.Delete');
    final repository = ref.read(adminRepositoryProvider);

    Future<void> run(Future<String?> Function() action) async {
      final done = await runAction(context, action);
      // Every period-scoped screen reads this list.
      if (done) ref.invalidate(periodsProvider);
    }

    Future<void> edit([Period? period]) async {
      final saved = await showModalBottomSheet<bool>(
        context: context,
        isScrollControlled: true,
        showDragHandle: true,
        builder: (_) => _PeriodForm(period: period),
      );
      if (saved == true) ref.invalidate(periodsProvider);
    }

    Future<void> confirmThen(String title, String body, String action, Future<String?> Function() call) async {
      if (await confirmAction(context, title: title, body: body, action: action) && context.mounted) {
        await run(call);
      }
    }

    return Scaffold(
      floatingActionButton: canChangeShared(session, 'Periods.Add')
          ? FloatingActionButton(tooltip: l10n.addPeriod, onPressed: edit, child: const Icon(Icons.add))
          : null,
      body: asyncList(
        value: ref.watch(periodsProvider),
        onRefresh: () => quietly(ref.refresh(periodsProvider.future)),
        onRetry: () => ref.invalidate(periodsProvider),
        padding: const EdgeInsets.fromLTRB(16, 12, 16, 96),
        empty: EmptyView(icon: Icons.date_range_outlined, text: l10n.noPeriods),
        item: (period) => Card(
          child: Padding(
            padding: const EdgeInsets.fromLTRB(16, 10, 4, 12),
            child: Row(crossAxisAlignment: CrossAxisAlignment.start, children: [
              Expanded(
                child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
                  Padding(
                    padding: const EdgeInsets.only(top: 4),
                    child: Text(period.name, style: const TextStyle(fontWeight: FontWeight.w600)),
                  ),
                  const SizedBox(height: 2),
                  Text(
                    '${formatDate(period.startDate, language)} – ${formatDate(period.endDate, language)}',
                    style: const TextStyle(fontSize: 12, color: AppColors.textTertiary),
                  ),
                  if (period.isCurrent || period.isClosed) ...[
                    const SizedBox(height: 6),
                    Wrap(spacing: 6, children: [
                      if (period.isCurrent) Tag(text: l10n.periodIsCurrent, icon: Icons.star_outline),
                      if (period.isClosed)
                        Tag(text: l10n.periodIsClosed, icon: Icons.lock_outline, color: const Color(0xFF6B6B80)),
                    ]),
                  ],
                ]),
              ),
              if (canEdit || canDelete)
                PopupMenuButton<String>(
                  onSelected: (value) => switch (value) {
                    'edit' => edit(period),
                    'current' => run(() => repository.setCurrentPeriod(period.id)),
                    'close' => confirmThen(
                        l10n.closePeriodConfirm, l10n.closePeriodBody, l10n.closePeriod,
                        () => repository.closePeriod(period.id)),
                    'reopen' => run(() => repository.reopenPeriod(period.id)),
                    _ => confirmThen(l10n.deleteConfirmTitle, period.name, l10n.delete,
                        () => repository.deletePeriod(period.id)),
                  },
                  itemBuilder: (_) => [
                    if (canEdit) PopupMenuItem(value: 'edit', child: Text(l10n.edit)),
                    if (canEdit && !period.isCurrent)
                      PopupMenuItem(value: 'current', child: Text(l10n.setCurrentPeriod)),
                    if (canEdit && !period.isClosed) PopupMenuItem(value: 'close', child: Text(l10n.closePeriod)),
                    if (canEdit && period.isClosed) PopupMenuItem(value: 'reopen', child: Text(l10n.reopenPeriod)),
                    if (canDelete) PopupMenuItem(value: 'delete', child: Text(l10n.delete)),
                  ],
                ),
            ]),
          ),
        ),
      ),
    );
  }
}

class _PeriodForm extends ConsumerStatefulWidget {
  const _PeriodForm({this.period});

  final Period? period;

  @override
  ConsumerState<_PeriodForm> createState() => _PeriodFormState();
}

class _PeriodFormState extends ConsumerState<_PeriodForm> {
  final _form = GlobalKey<FormState>();
  late final _name = TextEditingController(text: widget.period?.name ?? '');
  late DateTime? _start = widget.period?.startDate.toLocal();
  late DateTime? _end = widget.period?.endDate.toLocal();
  bool _isCurrent = false;
  bool _busy = false;
  String? _dateError;

  @override
  void dispose() {
    _name.dispose();
    super.dispose();
  }

  Future<void> _pick({required bool start}) async {
    final now = DateTime.now();
    final picked = await showDatePicker(
      context: context,
      initialDate: (start ? _start : _end) ?? _start ?? now,
      firstDate: DateTime(now.year - 5),
      lastDate: DateTime(now.year + 5),
    );
    if (picked != null) setState(() => start ? _start = picked : _end = picked);
  }

  Future<void> _save() async {
    final l10n = AppLocalizations.of(context);
    final datesOk = _start != null && _end != null && _end!.isAfter(_start!);
    setState(() => _dateError = datesOk ? null : l10n.periodDatesInvalid);
    if (!_form.currentState!.validate() || !datesOk) return;

    setState(() => _busy = true);
    final repository = ref.read(adminRepositoryProvider);
    final existing = widget.period;
    final done = await runAction(
      context,
      () => existing == null
          ? repository.createPeriod(name: _name.text.trim(), start: _start!, end: _end!, isCurrent: _isCurrent)
          : repository.updatePeriod(existing.id, name: _name.text.trim(), start: _start!, end: _end!),
    );
    if (!mounted) return;
    setState(() => _busy = false);
    if (done) Navigator.pop(context, true);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final language = ref.watch(languageProvider);

    Widget dateField(String label, DateTime? value, bool start) => Expanded(
          child: InkWell(
            borderRadius: BorderRadius.circular(10),
            onTap: () => _pick(start: start),
            child: InputDecorator(
              decoration: InputDecoration(labelText: label, suffixIcon: const Icon(Icons.event, size: 20)),
              child: Text(value == null ? '—' : formatDate(value, language)),
            ),
          ),
        );

    return SheetForm(
      formKey: _form,
      title: widget.period == null ? l10n.addPeriod : l10n.editPeriod,
      busy: _busy,
      onSave: _save,
      children: [
        TextFormField(
          controller: _name,
          decoration: InputDecoration(labelText: l10n.name),
          maxLength: 50,
          validator: (value) => (value ?? '').trim().isEmpty ? l10n.fieldRequired : null,
        ),
        const SizedBox(height: 4),
        Row(children: [
          dateField(l10n.startDate, _start, true),
          const SizedBox(width: 12),
          dateField(l10n.endDate, _end, false),
        ]),
        if (_dateError != null)
          Padding(
            padding: const EdgeInsets.only(top: 6, left: 12),
            child: Text(_dateError!, style: const TextStyle(fontSize: 12, color: AppColors.danger)),
          ),
        if (widget.period == null)
          SwitchListTile(
            contentPadding: EdgeInsets.zero,
            title: Text(l10n.makeCurrentPeriod),
            value: _isCurrent,
            onChanged: (value) => setState(() => _isCurrent = value),
          ),
      ],
    );
  }
}
