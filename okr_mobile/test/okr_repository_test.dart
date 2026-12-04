import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:okr_mobile/core/api/api_exception.dart';
import 'package:okr_mobile/core/auth/auth_controller.dart';
import 'package:okr_mobile/features/inbox/inbox_providers.dart';
import 'package:okr_mobile/features/okrs/okr_models.dart';
import 'package:okr_mobile/features/okrs/okr_providers.dart';

import 'support.dart';

class _SignedOutAuth extends AuthController {
  @override
  AuthState build() => const SignedOut();
}

Dio dioWith(FakeAdapter adapter) => Dio(BaseOptions(baseUrl: 'http://api.test/api/'))..httpClientAdapter = adapter;

void main() {
  group('progress update', () {
    test('moves the key result, then records the move', () async {
      final adapter = FakeAdapter((_) => json(200, {'message': 'ok'}));
      final saved = await OkrRepository(dioWith(adapter))
          .updateProgress(keyResultId: 10, from: 40, to: 55, note: 'Shipped the beta');

      expect(saved, isTrue);
      expect(adapter.requests.map((r) => '${r.method} ${r.path}'),
          ['PUT KeyResult/10', 'POST KeyResultTransaction/create']);
      expect(adapter.requests.first.data, {'progress': 55});
      expect(adapter.requests.last.data,
          {'keyResultId': 10, 'content': 'Shipped the beta', 'startingRate': 40, 'endingRate': 55});
    });

    test('a failed history entry does not undo the update', () async {
      final adapter = FakeAdapter((r) => r.method == 'PUT' ? json(200, {}) : json(400, {'message': 'no'}));
      final saved = await OkrRepository(dioWith(adapter))
          .updateProgress(keyResultId: 10, from: 40, to: 0, note: 'x');

      expect(saved, isFalse);
    });

    test('a refused update stops before the history and keeps the API sentence', () async {
      final adapter = FakeAdapter((_) => json(400, {'message': 'Dönem kapatıldı.'}));

      await expectLater(
        OkrRepository(dioWith(adapter)).updateProgress(keyResultId: 10, from: 40, to: 50, note: 'x'),
        throwsA(isA<ApiException>().having((e) => e.message, 'message', 'Dönem kapatıldı.')),
      );
      expect(adapter.requests, hasLength(1));
    });
  });

  test('objectives parse the API shape, key results included', () async {
    final adapter = FakeAdapter((_) => json(200, [
          {
            'periodId': 2,
            'id': 5,
            'title': 'Frontend training',
            'weight': 25,
            'progress': 83,
            'statusId': 2,
            'companyObjectiveTitle': 'Team productivity',
            'keyResults': [
              {'id': 9, 'title': 'React course', 'targetDate': '2026-12-09T22:34:17', 'progress': 100, 'weight': 1},
              {'id': 10, 'title': 'Three projects', 'progress': 66, 'weight': 1, 'isProgressDerived': true},
            ],
          },
        ]));

    final objectives = await OkrRepository(dioWith(adapter)).objectives(3, 2);

    expect(adapter.requests.single.uri.toString(), 'http://api.test/api/OkrObjective/3?periodId=2');
    expect(objectives.single.status, ObjectiveStatus.completed);
    expect(objectives.single.keyResults.map((k) => k.progress), [100, 66]);
    expect(objectives.single.keyResults.last.isProgressDerived, isTrue);
    expect(objectives.single.keyResults.last.targetDate, isNull);
  });

  test('history comes newest first', () async {
    final adapter = FakeAdapter((_) => json(200, [
          {'id': 1, 'startingRate': 0, 'endingRate': 20, 'updatedDate': '2026-11-01T10:00:00'},
          {'id': 2, 'startingRate': 20, 'endingRate': 50, 'updatedDate': '2026-12-01T10:00:00'},
        ]));

    final history = await OkrRepository(dioWith(adapter)).history(10);

    expect(history.map((c) => c.id), [2, 1]);
  });

  group('period shown', () {
    final periods = [
      Period.fromJson({'id': 3, 'name': '2027-Q1', 'isCurrent': false}),
      Period.fromJson({'id': 2, 'name': '2026-Q4', 'isCurrent': true}),
    ];

    test('the picked one, else the current one', () {
      expect(resolvePeriod(periods, 3)?.id, 3);
      expect(resolvePeriod(periods, null)?.id, 2);
      expect(resolvePeriod(periods, 99)?.id, 2);
      expect(resolvePeriod(const [], null), isNull);
    });
  });

  test('subordinates read through the { message, data } envelope', () async {
    final adapter = FakeAdapter((_) => json(200, {
          'message': 'listed',
          'data': [
            {'id': 3, 'firstName': 'Jane', 'lastName': 'Developer', 'departmentName': ''},
          ],
        }));

    final team = await InboxRepository(dioWith(adapter)).subordinates(2);

    expect(team.single.name, 'Jane Developer');
    expect(team.single.department, isNull);
  });

  test('while signed out the inbox asks the API about nobody', () async {
    final adapter = FakeAdapter((_) => json(200, []));
    final container = ProviderContainer(
      retry: (_, _) => null,
      overrides: [
        authProvider.overrideWith(_SignedOutAuth.new),
        inboxRepositoryProvider.overrideWithValue(InboxRepository(dioWith(adapter))),
      ],
    );
    addTearDown(container.dispose);

    expect(await container.read(teamProvider.future), isEmpty);
    expect(await container.read(suggestionsProvider.future), isEmpty);
    expect(adapter.requests, isEmpty);
  });

  test('approving returns the API sentence for the confirmation', () async {
    final adapter = FakeAdapter((_) => json(200, {'message': 'Öneri kabul edildi.'}));

    expect(await InboxRepository(dioWith(adapter)).approve(7), 'Öneri kabul edildi.');
    expect(adapter.requests.single.path, 'Suggestion/approve/7');
  });
}
