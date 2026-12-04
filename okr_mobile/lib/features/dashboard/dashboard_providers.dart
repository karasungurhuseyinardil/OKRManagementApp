import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/api/api_exception.dart';
import '../../core/auth/auth_controller.dart';
import '../../core/auth/session.dart';
import 'dashboard_models.dart';

class DashboardRepository {
  DashboardRepository(this._dio);

  final Dio _dio;

  /// The three calls behind one screen, in parallel. Throws [ApiException].
  Future<DashboardData> load(DashboardScope scope) async {
    final query = {'scope': scope.wire};
    try {
      final results = await Future.wait([
        _dio.get<Map<String, dynamic>>('Dashboard/summary', queryParameters: query),
        _dio.get<Map<String, dynamic>>('Dashboard/trend', queryParameters: query),
        _dio.get<Map<String, dynamic>>('Dashboard/attention', queryParameters: query),
      ]);
      return DashboardData(
        summary: DashboardSummary.fromJson(results[0].data ?? const {}),
        trend: DashboardData.trendFromJson(results[1].data ?? const {}),
        attention: DashboardAttention.fromJson(results[2].data ?? const {}),
      );
    } catch (error) {
      throw ApiException.from(error);
    }
  }
}

final dashboardRepositoryProvider = Provider<DashboardRepository>(
  (ref) => DashboardRepository(ref.watch(apiDioProvider)),
);

/// The scopes this person may open, with the same rules as the web app and
/// the API: a scope offered here is one the API will answer.
List<DashboardScope> scopesFor(Session session) => [
      DashboardScope.me,
      if (session.can('TeamOKRs.View') || session.can('OrganizationTree.View') || session.can('Reports.View'))
        DashboardScope.team,
      if (session.can('Reports.View') || session.isDepartmentManager) DashboardScope.department,
      if (session.can('Reports.View')) DashboardScope.company,
    ];

class ScopeController extends Notifier<DashboardScope> {
  @override
  DashboardScope build() => DashboardScope.me;

  void select(DashboardScope scope) => state = scope;
}

final scopeProvider = NotifierProvider<ScopeController, DashboardScope>(ScopeController.new);

final dashboardProvider = FutureProvider.autoDispose.family<DashboardData, DashboardScope>(
  (ref, scope) => ref.watch(dashboardRepositoryProvider).load(scope),
);
