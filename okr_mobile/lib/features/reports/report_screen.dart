import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/api/api_exception.dart';
import '../../core/api/json.dart';
import '../../core/auth/auth_controller.dart';
import '../../core/format.dart';
import '../../core/language.dart';
import '../../core/theme.dart';
import '../../core/widgets.dart';
import '../../l10n/app_localizations.dart';
import '../okrs/okr_list_view.dart';
import '../okrs/period_scope.dart';

class DepartmentReport {
  const DepartmentReport({
    required this.name,
    required this.userCount,
    required this.objectiveCount,
    required this.completed,
    required this.atRisk,
    required this.cancelled,
    required this.averageProgress,
  });

  final String name;
  final int userCount;
  final int objectiveCount;
  final int completed;
  final int atRisk;
  final int cancelled;
  final int averageProgress;

  factory DepartmentReport.fromJson(Map<String, dynamic> json) => DepartmentReport(
        name: asText(json['departmentName']),
        userCount: asInt(json['userCount']),
        objectiveCount: asInt(json['objectiveCount']),
        completed: asInt(json['completedObjectiveCount']),
        atRisk: asInt(json['atRiskObjectiveCount']),
        cancelled: asInt(json['cancelledObjectiveCount']),
        averageProgress: asInt(json['averageProgress']),
      );
}

/// A period's figures for the whole company, and per department.
class PeriodReport {
  const PeriodReport({
    required this.companyObjectiveCount,
    required this.companyAverageProgress,
    required this.objectiveCount,
    required this.completed,
    required this.atRisk,
    required this.cancelled,
    required this.averageProgress,
    required this.keyResultCount,
    required this.departments,
  });

  final int companyObjectiveCount;
  final int companyAverageProgress;
  final int objectiveCount;
  final int completed;
  final int atRisk;
  final int cancelled;
  final int averageProgress;
  final int keyResultCount;
  final List<DepartmentReport> departments;

  factory PeriodReport.fromJson(Map<String, dynamic> json) => PeriodReport(
        companyObjectiveCount: asInt(json['companyObjectiveCount']),
        companyAverageProgress: asInt(json['companyAverageProgress']),
        objectiveCount: asInt(json['objectiveCount']),
        completed: asInt(json['completedObjectiveCount']),
        atRisk: asInt(json['atRiskObjectiveCount']),
        cancelled: asInt(json['cancelledObjectiveCount']),
        averageProgress: asInt(json['averageProgress']),
        keyResultCount: asInt(json['keyResultCount']),
        departments: asList(json['departments']).map(DepartmentReport.fromJson).toList(),
      );
}

final periodReportProvider = FutureProvider.autoDispose.family<PeriodReport, int>((ref, periodId) async {
  try {
    final response = await ref.watch(apiDioProvider).get<dynamic>('Report/period/$periodId');
    final body = unwrap(response.data);
    return PeriodReport.fromJson(body is Map<String, dynamic> ? body : const {});
  } catch (error) {
    throw ApiException.from(error);
  }
});

/// The web's report, without the CSV export: a file to download is a desk task.
class ReportScreen extends ConsumerWidget {
  const ReportScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);

    return Scaffold(
      appBar: AppBar(title: Text(l10n.navReports)),
      body: PeriodScope(builder: (context, periods, period) {
        final report = ref.watch(periodReportProvider(period.id));
        final language = ref.watch(languageProvider);

        return asyncList(
          value: report.whenData((value) => value.departments),
          onRefresh: () => quietly(ref.refresh(periodReportProvider(period.id).future)),
          onRetry: () => ref.invalidate(periodReportProvider(period.id)),
          header: [
            PeriodPicker(periods: periods, selected: period),
            const SizedBox(height: 16),
            if (report.value case final value?) ...[
              _Figures(report: value, language: language),
              const SizedBox(height: 24),
              Text(l10n.reportDepartments,
                  style: const TextStyle(fontSize: 13, fontWeight: FontWeight.w600, color: AppColors.textSecondary)),
              const SizedBox(height: 10),
            ],
          ],
          empty: EmptyView(icon: Icons.apartment, text: l10n.reportEmpty),
          item: (row) => Card(
            child: Padding(
              padding: const EdgeInsets.all(14),
              child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
                Row(children: [
                  Expanded(child: Text(row.name, style: const TextStyle(fontWeight: FontWeight.w600))),
                  Text(l10n.peopleCount(row.userCount),
                      style: const TextStyle(fontSize: 12, color: AppColors.textTertiary)),
                ]),
                const SizedBox(height: 8),
                Row(children: [
                  Expanded(child: ProgressTrack(value: row.averageProgress)),
                  const SizedBox(width: 10),
                  Text(formatPercent(row.averageProgress, language),
                      style: const TextStyle(fontSize: 13, fontWeight: FontWeight.w600)),
                ]),
                const SizedBox(height: 6),
                Text(
                  l10n.reportRowCounts(row.objectiveCount, row.completed, row.atRisk, row.cancelled),
                  style: const TextStyle(fontSize: 12, color: AppColors.textMuted),
                ),
              ]),
            ),
          ),
        );
      }),
    );
  }
}

class _Figures extends StatelessWidget {
  const _Figures({required this.report, required this.language});

  final PeriodReport report;
  final String language;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final figures = [
      (l10n.reportCompanyObjectives, '${report.companyObjectiveCount}',
          l10n.reportAverage(formatPercent(report.companyAverageProgress, language))),
      (l10n.reportObjectives, '${report.objectiveCount}',
          l10n.reportAverage(formatPercent(report.averageProgress, language))),
      (l10n.reportCompleted, '${report.completed}', l10n.reportCancelled(report.cancelled)),
      (l10n.reportAtRisk, '${report.atRisk}', l10n.kpiObjectivesSub(report.keyResultCount)),
    ];

    return GridView.count(
      crossAxisCount: 2,
      shrinkWrap: true,
      physics: const NeverScrollableScrollPhysics(),
      mainAxisSpacing: 10,
      crossAxisSpacing: 10,
      childAspectRatio: 1.6,
      children: [
        for (final (label, value, sub) in figures)
          Card(
            child: Padding(
              padding: const EdgeInsets.all(14),
              child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
                Text(label, style: const TextStyle(fontSize: 12, color: AppColors.textTertiary)),
                const Spacer(),
                Text(value, style: const TextStyle(fontSize: 24, fontWeight: FontWeight.w700)),
                Text(sub, style: const TextStyle(fontSize: 11, color: AppColors.textMuted)),
              ]),
            ),
          ),
      ],
    );
  }
}
