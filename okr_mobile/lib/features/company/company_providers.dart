import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/api/api_exception.dart';
import '../../core/api/json.dart';
import '../../core/auth/auth_controller.dart';
import 'company_models.dart';

class CompanyRepository {
  CompanyRepository(this._dio);

  final Dio _dio;

  Future<T> _call<T>(Future<T> Function() body) async {
    try {
      return await body();
    } catch (error) {
      throw ApiException.from(error);
    }
  }

  static String? _message(Object? body) => body is Map && body['message'] is String ? body['message'] as String : null;

  Future<List<CompanyObjective>> list(int periodId) => _call(() async {
        final response = await _dio.get<dynamic>('CompanyObjective', queryParameters: {'periodId': periodId});
        return asList(unwrap(response.data)).map(CompanyObjective.fromJson).toList();
      });

  Future<CompanyObjectiveDetail> detail(int id) => _call(() async {
        final body = unwrap((await _dio.get<dynamic>('CompanyObjective/$id')).data);
        return CompanyObjectiveDetail.fromJson(body is Map<String, dynamic> ? body : const {});
      });

  Future<String?> add({required String title, required int weight, required int periodId}) => _call(() async =>
      _message((await _dio.post<dynamic>('CompanyObjective/add', data: {
        'title': title,
        'weight': weight,
        'periodId': periodId,
      }))
          .data));

  /// Only what is given changes. Progress is left out for derived objectives.
  Future<String?> update(int id, {String? title, int? weight, int? progress}) => _call(() async =>
      _message((await _dio.put<dynamic>('CompanyObjective/$id', data: {
        'title': ?title,
        'weight': ?weight,
        'progress': ?progress,
      }))
          .data));

  Future<String?> delete(int id) => _call(() async => _message((await _dio.delete<dynamic>('CompanyObjective/$id')).data));

  Future<CarryOverResult> carryOver({required int fromPeriodId, required int toPeriodId}) => _call(() async {
        final body = (await _dio.post<dynamic>('CompanyObjective/carry-over', data: {
          'fromPeriodId': fromPeriodId,
          'toPeriodId': toPeriodId,
        }))
            .data;
        final data = unwrap(body);
        final map = data is Map<String, dynamic> ? data : const <String, dynamic>{};
        return (copied: asInt(map['copiedCount']), skipped: asInt(map['skippedCount']), message: _message(body));
      });
}

final companyRepositoryProvider = Provider<CompanyRepository>((ref) => CompanyRepository(ref.watch(apiDioProvider)));

final companyObjectivesProvider = FutureProvider.autoDispose.family<List<CompanyObjective>, int>(
  (ref, periodId) => ref.watch(companyRepositoryProvider).list(periodId),
);

final companyObjectiveDetailProvider = FutureProvider.autoDispose.family<CompanyObjectiveDetail, int>(
  (ref, id) => ref.watch(companyRepositoryProvider).detail(id),
);
