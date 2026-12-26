import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/api/api_exception.dart';
import '../../core/api/json.dart';
import '../../core/auth/auth_controller.dart';
import 'okr_models.dart';

class OkrRepository {
  OkrRepository(this._dio);

  final Dio _dio;

  Future<T> _call<T>(Future<T> Function() body) async {
    try {
      return await body();
    } catch (error) {
      throw ApiException.from(error);
    }
  }

  /// Newest first, as the API lists them.
  Future<List<Period>> periods() => _call(() async {
        final response = await _dio.get<dynamic>('Period');
        return asList(unwrap(response.data)).map(Period.fromJson).toList();
      });

  Future<List<Objective>> objectives(int userId, int periodId) => _call(() async {
        final response = await _dio.get<dynamic>('OkrObjective/$userId', queryParameters: {'periodId': periodId});
        return asList(unwrap(response.data)).map(Objective.fromJson).toList();
      });

  Future<List<CheckIn>> history(int keyResultId) => _call(() async {
        final response = await _dio.get<dynamic>('KeyResultTransaction/$keyResultId');
        final entries = asList(unwrap(response.data)).map(CheckIn.fromJson).toList();
        entries.sort((a, b) => b.date.compareTo(a.date));
        return entries;
      });

  /// Moves the key result. The API writes the history entry in the same step,
  /// from the figure it holds, and words it itself when [note] is empty.
  /// A measured key result takes its [value], any other its [progress].
  Future<void> checkIn({required int keyResultId, int? progress, num? value, String note = ''}) =>
      _call(() => _dio.post<dynamic>('KeyResult/$keyResultId/check-in',
          data: {'progress': ?progress, 'value': ?value, 'note': note}));
}

final okrRepositoryProvider = Provider<OkrRepository>((ref) => OkrRepository(ref.watch(apiDioProvider)));

final periodsProvider = FutureProvider.autoDispose<List<Period>>((ref) => ref.watch(okrRepositoryProvider).periods());

/// The period a list shows: the one picked, else the current one, else the newest.
class SelectedPeriod extends Notifier<int?> {
  @override
  int? build() => null;

  void select(int id) => state = id;
}

final selectedPeriodProvider = NotifierProvider<SelectedPeriod, int?>(SelectedPeriod.new);

Period? resolvePeriod(List<Period> periods, int? selectedId) {
  if (periods.isEmpty) return null;
  return periods.where((p) => p.id == selectedId).firstOrNull ??
      periods.where((p) => p.isCurrent).firstOrNull ??
      periods.first;
}

typedef ObjectivesKey = ({int userId, int periodId});

final objectivesProvider = FutureProvider.autoDispose.family<List<Objective>, ObjectivesKey>(
  (ref, key) => ref.watch(okrRepositoryProvider).objectives(key.userId, key.periodId),
);

final historyProvider = FutureProvider.autoDispose.family<List<CheckIn>, int>(
  (ref, keyResultId) => ref.watch(okrRepositoryProvider).history(keyResultId),
);
