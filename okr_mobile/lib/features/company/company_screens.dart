import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../core/auth/auth_controller.dart';
import '../../core/format.dart';
import '../../core/language.dart';
import '../../core/theme.dart';
import '../../core/widgets.dart';
import '../../l10n/app_localizations.dart';
import '../../routes.dart';
import '../okrs/okr_list_view.dart';
import '../okrs/okr_models.dart';
import '../okrs/period_scope.dart';
import 'company_models.dart';
import 'company_providers.dart';

/// Everyone reads the company objectives; adding, editing, deleting and
/// carrying over follow the CompanyOKRs permissions, and a closed period
/// takes changes away from all of them.
class CompanyOkrsScreen extends ConsumerWidget {
  const CompanyOkrsScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final auth = ref.watch(authProvider);
    if (auth is! SignedIn) return const SizedBox.shrink();
    final session = auth.session;

    return PeriodScope(title: l10n.navCompanyOkrs, builder: (context, periods, period) {
      final canAdd = session.can('CompanyOKRs.Add') && !period.isClosed;
      final targets = periods.where((p) => p.id != period.id && !p.isClosed).toList();

      return Scaffold(
        appBar: AppBar(
          title: Text(l10n.navCompanyOkrs),
          actions: [
            if (session.can('CompanyOKRs.Add') && targets.isNotEmpty)
              IconButton(
                tooltip: l10n.carryOver,
                icon: const Icon(Icons.redo),
                onPressed: () => _carryOver(context, ref, period, targets),
              ),
          ],
        ),
        floatingActionButton: canAdd
            ? FloatingActionButton(
                tooltip: l10n.addCompanyObjective,
                onPressed: () => _edit(context, ref, period: period),
                child: const Icon(Icons.add),
              )
            : null,
        body: _CompanyList(
          periods: periods,
          period: period,
          canEdit: session.can('CompanyOKRs.Edit') && !period.isClosed,
          canDelete: session.can('CompanyOKRs.Delete') && !period.isClosed,
          onEdit: (objective) => _edit(context, ref, period: period, objective: objective),
        ),
      );
    });
  }

  Future<void> _edit(BuildContext context, WidgetRef ref, {required Period period, CompanyObjective? objective}) async {
    final saved = await showModalBottomSheet<bool>(
      context: context,
      isScrollControlled: true,
      showDragHandle: true,
      builder: (_) => _CompanyObjectiveForm(period: period, objective: objective),
    );
    if (saved == true) ref.invalidate(companyObjectivesProvider(period.id));
  }

  Future<void> _carryOver(BuildContext context, WidgetRef ref, Period from, List<Period> targets) async {
    final l10n = AppLocalizations.of(context);
    var target = targets.firstWhere((p) => p.startDate.isAfter(from.startDate), orElse: () => targets.first);

    final confirmed = await showDialog<bool>(
      context: context,
      builder: (context) => StatefulBuilder(
        builder: (context, setState) => AlertDialog(
          title: Text(l10n.carryOver),
          content: Column(mainAxisSize: MainAxisSize.min, crossAxisAlignment: CrossAxisAlignment.start, children: [
            Text(l10n.carryOverIntro(from.name), style: const TextStyle(color: AppColors.textSecondary)),
            const SizedBox(height: 16),
            DropdownButtonFormField<int>(
              initialValue: target.id,
              decoration: InputDecoration(labelText: l10n.carryOverTarget, isDense: true),
              items: [for (final p in targets) DropdownMenuItem(value: p.id, child: Text(p.name))],
              onChanged: (id) => setState(() => target = targets.firstWhere((p) => p.id == id)),
            ),
          ]),
          actions: [
            TextButton(onPressed: () => Navigator.pop(context, false), child: Text(l10n.cancel)),
            TextButton(onPressed: () => Navigator.pop(context, true), child: Text(l10n.carryOver)),
          ],
        ),
      ),
    );
    if (confirmed != true || !context.mounted) return;

    try {
      final result = await ref
          .read(companyRepositoryProvider)
          .carryOver(fromPeriodId: from.id, toPeriodId: target.id);
      ref.invalidate(companyObjectivesProvider(target.id));
      if (context.mounted) showMessage(context, l10n.carryOverDone(result.copied, result.skipped));
    } catch (error) {
      if (context.mounted) showMessage(context, apiErrorText(l10n, error));
    }
  }
}

class _CompanyList extends ConsumerWidget {
  const _CompanyList({
    required this.periods,
    required this.period,
    required this.canEdit,
    required this.canDelete,
    required this.onEdit,
  });

  final List<Period> periods;
  final Period period;
  final bool canEdit;
  final bool canDelete;
  final void Function(CompanyObjective objective) onEdit;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final language = ref.watch(languageProvider);
    final objectives = ref.watch(companyObjectivesProvider(period.id));
    final totalWeight = objectives.value?.fold<int>(0, (sum, o) => sum + o.weight);

    Future<void> delete(CompanyObjective objective) async {
      final sure = await confirmAction(context,
          title: l10n.deleteConfirmTitle, body: objective.title, action: l10n.delete);
      if (!sure || !context.mounted) return;
      final done = await runAction(context, () => ref.read(companyRepositoryProvider).delete(objective.id));
      if (done) ref.invalidate(companyObjectivesProvider(period.id));
    }

    return asyncList(
      value: objectives,
      onRefresh: () => quietly(ref.refresh(companyObjectivesProvider(period.id).future)),
      onRetry: () => ref.invalidate(companyObjectivesProvider(period.id)),
      padding: const EdgeInsets.fromLTRB(16, 8, 16, 96),
      header: [
        PeriodPicker(periods: periods, selected: period),
        if (totalWeight != null && totalWeight > 0) ...[
          const SizedBox(height: 8),
          Text(l10n.totalWeight(totalWeight),
              style: TextStyle(
                fontSize: 12,
                color: totalWeight == 100 ? AppColors.textTertiary : AppColors.danger,
              )),
        ],
        const SizedBox(height: 12),
      ],
      empty: EmptyView(icon: Icons.business_outlined, text: l10n.companyOkrsEmpty),
      item: (objective) => Card(
        clipBehavior: Clip.antiAlias,
        child: InkWell(
          onTap: () => context.push(Routes.companyObjective(objective.id)),
          child: Padding(
            padding: const EdgeInsets.fromLTRB(16, 12, 4, 14),
            child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
              Row(crossAxisAlignment: CrossAxisAlignment.start, children: [
                Expanded(
                  child: Padding(
                    padding: const EdgeInsets.only(top: 10),
                    child: Text(objective.title, style: const TextStyle(fontSize: 15, fontWeight: FontWeight.w600)),
                  ),
                ),
                if (canEdit || canDelete)
                  PopupMenuButton<String>(
                    onSelected: (value) => value == 'edit' ? onEdit(objective) : delete(objective),
                    itemBuilder: (_) => [
                      if (canEdit) PopupMenuItem(value: 'edit', child: Text(l10n.edit)),
                      if (canDelete) PopupMenuItem(value: 'delete', child: Text(l10n.delete)),
                    ],
                  )
                else
                  const SizedBox(width: 12),
              ]),
              const SizedBox(height: 8),
              Padding(
                padding: const EdgeInsets.only(right: 12),
                child: Row(children: [
                  Expanded(child: ProgressTrack(value: objective.progress, height: 8)),
                  const SizedBox(width: 10),
                  Text(formatPercent(objective.progress, language), style: const TextStyle(fontWeight: FontWeight.w600)),
                ]),
              ),
              const SizedBox(height: 6),
              Wrap(spacing: 8, runSpacing: 4, crossAxisAlignment: WrapCrossAlignment.center, children: [
                Text(l10n.weightLabel(objective.weight),
                    style: const TextStyle(fontSize: 12, color: AppColors.textMuted)),
                if (objective.status != ObjectiveStatus.inProgress) _StatusTag(objective.status),
              ]),
            ]),
          ),
        ),
      ),
    );
  }
}

class _StatusTag extends StatelessWidget {
  const _StatusTag(this.status);

  final ObjectiveStatus status;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    return switch (status) {
      ObjectiveStatus.completed =>
        Tag(text: l10n.healthCompleted, icon: Icons.check_circle, color: const Color(0xFF338CED)),
      ObjectiveStatus.cancelled => Tag(text: l10n.healthCancelled, icon: Icons.block, color: const Color(0xFF6B6B80)),
      ObjectiveStatus.inProgress => const SizedBox.shrink(),
    };
  }
}

class _CompanyObjectiveForm extends ConsumerStatefulWidget {
  const _CompanyObjectiveForm({required this.period, this.objective});

  final Period period;
  final CompanyObjective? objective;

  @override
  ConsumerState<_CompanyObjectiveForm> createState() => _CompanyObjectiveFormState();
}

class _CompanyObjectiveFormState extends ConsumerState<_CompanyObjectiveForm> {
  final _form = GlobalKey<FormState>();
  late final _title = TextEditingController(text: widget.objective?.title ?? '');
  late final _weight = TextEditingController(text: widget.objective == null ? '' : '${widget.objective!.weight}');
  late final _progress = TextEditingController(text: widget.objective == null ? '' : '${widget.objective!.progress}');
  bool _busy = false;

  @override
  void dispose() {
    _title.dispose();
    _weight.dispose();
    _progress.dispose();
    super.dispose();
  }

  Future<void> _save() async {
    if (!_form.currentState!.validate()) return;
    setState(() => _busy = true);

    final repository = ref.read(companyRepositoryProvider);
    final existing = widget.objective;
    final title = _title.text.trim();
    final weight = int.parse(_weight.text);

    final done = await runAction(
      context,
      () => existing == null
          ? repository.add(title: title, weight: weight, periodId: widget.period.id)
          : repository.update(
              existing.id,
              title: title,
              weight: weight,
              progress: existing.isProgressDerived ? null : int.parse(_progress.text),
            ),
    );

    if (!mounted) return;
    setState(() => _busy = false);
    if (done) Navigator.pop(context, true);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final existing = widget.objective;

    String? percent(String? value) {
      final number = int.tryParse(value ?? '');
      if (number == null) return l10n.fieldRequired;
      if (number < 0 || number > 100) return l10n.percentRange;
      return null;
    }

    return SheetForm(
      formKey: _form,
      title: existing == null ? l10n.addCompanyObjective : l10n.editCompanyObjective,
      busy: _busy,
      onSave: _save,
      children: [
        TextFormField(
          controller: _title,
          decoration: InputDecoration(labelText: l10n.title),
          textCapitalization: TextCapitalization.sentences,
          validator: (value) => (value ?? '').trim().isEmpty ? l10n.fieldRequired : null,
        ),
        const SizedBox(height: 12),
        TextFormField(
          controller: _weight,
          decoration: InputDecoration(labelText: l10n.weight, suffixText: '%'),
          keyboardType: TextInputType.number,
          inputFormatters: [FilteringTextInputFormatter.digitsOnly],
          validator: percent,
        ),
        if (existing != null) ...[
          const SizedBox(height: 12),
          if (existing.isProgressDerived)
            Text(l10n.progressDerivedNote, style: const TextStyle(fontSize: 12, color: AppColors.textTertiary))
          else
            TextFormField(
              controller: _progress,
              decoration: InputDecoration(labelText: l10n.progress, suffixText: '%'),
              keyboardType: TextInputType.number,
              inputFormatters: [FilteringTextInputFormatter.digitsOnly],
              validator: percent,
            ),
        ],
      ],
    );
  }
}

/// A company objective and the objectives aligned to it.
class CompanyObjectiveScreen extends ConsumerWidget {
  const CompanyObjectiveScreen({super.key, required this.id});

  final int id;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final language = ref.watch(languageProvider);
    final detail = ref.watch(companyObjectiveDetailProvider(id));

    return Scaffold(
      appBar: AppBar(title: Text(l10n.companyObjective)),
      body: switch (detail) {
        AsyncData(:final value) => asyncList(
            value: AsyncData(value.objectives),
            onRefresh: () => quietly(ref.refresh(companyObjectiveDetailProvider(id).future)),
            onRetry: () => ref.invalidate(companyObjectiveDetailProvider(id)),
            header: [
              Text(value.title, style: const TextStyle(fontSize: 20, fontWeight: FontWeight.w700)),
              const SizedBox(height: 12),
              Row(children: [
                Expanded(child: ProgressTrack(value: value.progress, height: 10)),
                const SizedBox(width: 12),
                Text(formatPercent(value.progress, language),
                    style: const TextStyle(fontSize: 16, fontWeight: FontWeight.w700)),
              ]),
              const SizedBox(height: 6),
              Text(l10n.weightLabel(value.weight), style: const TextStyle(fontSize: 12, color: AppColors.textMuted)),
              const SizedBox(height: 24),
              Text(l10n.alignedObjectives,
                  style: const TextStyle(fontSize: 13, fontWeight: FontWeight.w600, color: AppColors.textSecondary)),
              const SizedBox(height: 10),
            ],
            empty: EmptyView(icon: Icons.link_off, text: l10n.alignedObjectivesEmpty),
            item: (objective) => Card(
              child: Padding(
                padding: const EdgeInsets.all(14),
                child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
                  Row(children: [
                    Expanded(child: Text(objective.title, style: const TextStyle(fontWeight: FontWeight.w600))),
                    if (objective.status != ObjectiveStatus.inProgress) _StatusTag(objective.status),
                  ]),
                  if (objective.owner != null) ...[
                    const SizedBox(height: 2),
                    Text(objective.owner!, style: const TextStyle(fontSize: 12, color: AppColors.textTertiary)),
                  ],
                  const SizedBox(height: 8),
                  Row(children: [
                    Expanded(child: ProgressTrack(value: objective.progress)),
                    const SizedBox(width: 10),
                    Text(formatPercent(objective.progress, language),
                        style: const TextStyle(fontSize: 13, fontWeight: FontWeight.w600)),
                  ]),
                  const SizedBox(height: 4),
                  Text(l10n.keyResultCount(objective.keyResultCount),
                      style: const TextStyle(fontSize: 12, color: AppColors.textMuted)),
                ]),
              ),
            ),
          ),
        AsyncError(:final error) => ListView(children: [
            ErrorView(error: error, onRetry: () => ref.invalidate(companyObjectiveDetailProvider(id))),
          ]),
        _ => const LoadingView(),
      },
    );
  }
}
