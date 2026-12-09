import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/widgets.dart';
import '../../l10n/app_localizations.dart';
import 'okr_models.dart';
import 'okr_providers.dart';

/// Loads the periods and hands the screen the one picked, so a period-scoped
/// screen only has to say what it shows for it.
class PeriodScope extends ConsumerWidget {
  const PeriodScope({super.key, required this.builder, this.title});

  final Widget Function(BuildContext context, List<Period> periods, Period period) builder;

  /// For a screen whose own scaffold needs the period: the loading and error
  /// states then get a page of their own with this title.
  final String? title;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final title = this.title;
    Widget page(Widget body) => title == null ? body : Scaffold(appBar: AppBar(title: Text(title)), body: body);

    return switch (ref.watch(periodsProvider)) {
      AsyncData(:final value) => switch (resolvePeriod(value, ref.watch(selectedPeriodProvider))) {
          final Period period => builder(context, value, period),
          null => page(ListView(children: [
              EmptyView(icon: Icons.event_busy, text: AppLocalizations.of(context).noPeriods),
            ])),
        },
      AsyncError(:final error) => page(ListView(children: [
          ErrorView(error: error, onRetry: () => ref.invalidate(periodsProvider)),
        ])),
      _ => page(const LoadingView()),
    };
  }
}
