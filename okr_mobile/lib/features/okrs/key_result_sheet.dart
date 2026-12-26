import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/format.dart';
import '../../core/language.dart';
import '../../core/theme.dart';
import '../../core/widgets.dart';
import '../../l10n/app_localizations.dart';
import '../dashboard/dashboard_providers.dart';
import 'okr_models.dart';
import 'okr_providers.dart';

Future<void> showKeyResultSheet(
  BuildContext context, {
  required KeyResult keyResult,
  required ObjectivesKey objectiveKey,
  required bool editable,
}) {
  return showModalBottomSheet<void>(
    context: context,
    isScrollControlled: true,
    showDragHandle: true,
    useSafeArea: true,
    backgroundColor: AppColors.surface,
    builder: (_) => KeyResultSheet(keyResult: keyResult, objectiveKey: objectiveKey, editable: editable),
  );
}

/// A key result up close: enter progress when allowed, and read its history.
class KeyResultSheet extends ConsumerStatefulWidget {
  const KeyResultSheet({super.key, required this.keyResult, required this.objectiveKey, required this.editable});

  final KeyResult keyResult;
  final ObjectivesKey objectiveKey;
  final bool editable;

  @override
  ConsumerState<KeyResultSheet> createState() => _KeyResultSheetState();
}

class _KeyResultSheetState extends ConsumerState<KeyResultSheet> {
  late int _saved = widget.keyResult.progress;
  late double _value = _saved.toDouble();
  late num _savedMeasure = widget.keyResult.currentValue ?? widget.keyResult.startValue ?? 0;
  late final _measure = TextEditingController(text: editableNumber(_savedMeasure, ref.read(languageProvider)));
  final _note = TextEditingController();
  bool _busy = false;
  String? _error;

  @override
  void dispose() {
    _measure.dispose();
    _note.dispose();
    super.dispose();
  }

  Future<void> _save() async {
    final l10n = AppLocalizations.of(context);
    final keyResult = widget.keyResult;
    final measure = keyResult.isMeasured ? parseNumber(_measure.text) : null;
    final to = measure == null ? _value.round() : keyResult.progressAt(measure);

    setState(() {
      _busy = true;
      _error = null;
    });

    try {
      await ref.read(okrRepositoryProvider).checkIn(
            keyResultId: keyResult.id,
            progress: keyResult.isMeasured ? null : to,
            value: measure,
            note: _note.text.trim(),
          );

      // Everything that shows this number reads it again.
      ref.invalidate(objectivesProvider(widget.objectiveKey));
      ref.invalidate(historyProvider(widget.keyResult.id));
      ref.invalidate(dashboardProvider);

      if (!mounted) return;
      setState(() {
        _saved = to;
        if (measure != null) _savedMeasure = measure;
        _note.clear();
      });
      showMessage(context, l10n.progressSaved);
    } catch (error) {
      if (mounted) setState(() => _error = apiErrorText(l10n, error));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final language = ref.watch(languageProvider);
    final keyResult = widget.keyResult;
    final history = ref.watch(historyProvider(keyResult.id));
    final measured = keyResult.isMeasured;
    final measure = parseNumber(_measure.text);
    final changed = measured ? measure != null && measure != _savedMeasure : _value.round() != _saved;
    final progress = measured && widget.editable && changed ? keyResult.progressAt(measure!) : (measured ? _saved : _value.round());

    return Padding(
      padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
      child: DraggableScrollableSheet(
        expand: false,
        initialChildSize: 0.75,
        minChildSize: 0.4,
        maxChildSize: 0.95,
        builder: (context, controller) => ListView(
          controller: controller,
          padding: const EdgeInsets.fromLTRB(20, 0, 20, 24),
          children: [
            Text(keyResult.title, style: const TextStyle(fontSize: 18, fontWeight: FontWeight.w600)),
            if (keyResult.targetDate != null) ...[
              const SizedBox(height: 4),
              Text(l10n.dueOn(formatShortDate(keyResult.targetDate!, language)),
                  style: const TextStyle(fontSize: 13, color: AppColors.textTertiary)),
            ],
            const SizedBox(height: 20),
            Row(children: [
              Expanded(child: ProgressTrack(value: progress, height: 10)),
              const SizedBox(width: 12),
              Text(formatPercent(progress, language),
                  style: const TextStyle(fontSize: 22, fontWeight: FontWeight.w700, fontFeatures: [FontFeature.tabularFigures()])),
            ]),
            if (measured) ...[
              const SizedBox(height: 8),
              Text(
                l10n.measureRange(
                  formatMeasure(keyResult.startValue ?? 0, keyResult.unit, language),
                  formatMeasure(keyResult.targetValue!, keyResult.unit, language),
                ),
                style: const TextStyle(fontSize: 13, color: AppColors.textSecondary),
              ),
            ],
            if (keyResult.isProgressDerived) ...[
              const SizedBox(height: 12),
              Row(children: [
                const Icon(Icons.call_split, size: 16, color: AppColors.textTertiary),
                const SizedBox(width: 6),
                Expanded(child: Text(l10n.derivedHint, style: const TextStyle(fontSize: 13, color: AppColors.textTertiary))),
              ]),
            ],
            if (widget.editable) ...[
              const SizedBox(height: 16),
              Text(l10n.updateProgress, style: const TextStyle(fontWeight: FontWeight.w600)),
              if (measured)
                Padding(
                  padding: const EdgeInsets.only(top: 12),
                  child: TextField(
                    key: const Key('measure-value'),
                    controller: _measure,
                    enabled: !_busy,
                    keyboardType: const TextInputType.numberWithOptions(decimal: true, signed: true),
                    decoration: InputDecoration(labelText: l10n.currentValue, suffixText: keyResult.unit),
                    onChanged: (_) => setState(() {}),
                  ),
                )
              else ...[
                Slider(
                  value: _value,
                  max: 100,
                  divisions: 100,
                  label: formatPercent(_value.round(), language),
                  onChanged: _busy ? null : (value) => setState(() => _value = value),
                ),
                Wrap(
                  spacing: 8,
                  children: [
                    for (final step in const [-10, -5, 5, 10])
                      ActionChip(
                        label: Text(step > 0 ? '+$step' : '$step'),
                        onPressed: _busy ? null : () => setState(() => _value = (_value + step).clamp(0, 100)),
                      ),
                  ],
                ),
              ],
              const SizedBox(height: 12),
              TextField(
                controller: _note,
                enabled: !_busy,
                maxLength: 1000,
                minLines: 1,
                maxLines: 4,
                decoration: InputDecoration(labelText: l10n.noteLabel),
              ),
              if (_error != null) ...[
                Text(_error!, style: const TextStyle(color: AppColors.danger)),
                const SizedBox(height: 8),
              ],
              FilledButton(
                onPressed: _busy || !changed ? null : _save,
                child: _busy
                    ? const SizedBox(width: 20, height: 20, child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white))
                    : Text(l10n.save),
              ),
            ],
            const SizedBox(height: 24),
            Text(l10n.historyTitle, style: const TextStyle(fontWeight: FontWeight.w600)),
            const SizedBox(height: 8),
            ...switch (history) {
              AsyncData(:final value) when value.isEmpty => [
                  Text(l10n.historyEmpty, style: const TextStyle(color: AppColors.textTertiary)),
                ],
              AsyncData(:final value) => [for (final entry in value) _CheckInRow(entry: entry, unit: keyResult.unit, language: language)],
              AsyncError(:final error) => [
                  Text(apiErrorText(l10n, error), style: const TextStyle(color: AppColors.textTertiary)),
                ],
              _ => [const Center(child: Padding(padding: EdgeInsets.all(16), child: CircularProgressIndicator()))],
            },
          ],
        ),
      ),
    );
  }
}

class _CheckInRow extends StatelessWidget {
  const _CheckInRow({required this.entry, required this.unit, required this.language});

  final CheckIn entry;
  final String? unit;
  final String language;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 8),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          const Padding(
            padding: EdgeInsets.only(top: 4),
            child: Icon(Icons.circle, size: 8, color: Color(0xFF338CED)),
          ),
          const SizedBox(width: 10),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  '${formatPercent(entry.startingRate, language)} → ${formatPercent(entry.endingRate, language)}'
                  '${entry.value == null ? '' : ' (${formatMeasure(entry.value!, unit, language)})'}',
                  style: const TextStyle(fontWeight: FontWeight.w600, fontFeatures: [FontFeature.tabularFigures()]),
                ),
                if (entry.content.isNotEmpty)
                  Text(entry.content, style: const TextStyle(fontSize: 13, color: AppColors.textSecondary)),
                Text('${entry.author} · ${formatShortDate(entry.date, language)}',
                    style: const TextStyle(fontSize: 12, color: AppColors.textMuted)),
              ],
            ),
          ),
        ],
      ),
    );
  }
}
