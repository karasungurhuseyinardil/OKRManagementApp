import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:okr_mobile/core/api/api_exception.dart';
import 'package:okr_mobile/core/auth/auth_controller.dart';
import 'package:okr_mobile/core/format.dart';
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
    test('sends the progress and the note in one call', () async {
      final adapter = FakeAdapter((_) => json(200, {'message': 'ok'}));
      await OkrRepository(dioWith(adapter)).checkIn(keyResultId: 10, progress: 0, note: 'Shipped the beta');

      expect(adapter.requests.map((r) => '${r.method} ${r.path}'), ['POST KeyResult/10/check-in']);
      expect(adapter.requests.single.data, {'progress': 0, 'note': 'Shipped the beta'});
    });

    test('a measured key result sends its value instead', () async {
      final adapter = FakeAdapter((_) => json(200, {'message': 'ok'}));
      await OkrRepository(dioWith(adapter)).checkIn(keyResultId: 10, value: 30.5);

      expect(adapter.requests.single.data, {'value': 30.5, 'note': ''});
    });

    test('a refused check-in keeps the API sentence', () async {
      final adapter = FakeAdapter((_) => json(400, {'message': 'Dönem kapatıldı.'}));

      await expectLater(
        OkrRepository(dioWith(adapter)).checkIn(keyResultId: 10, progress: 50),
        throwsA(isA<ApiException>().having((e) => e.message, 'message', 'Dönem kapatıldı.')),
      );
    });
  });

  test('a measured key result knows what a value would mean', () {
    final down = KeyResult.fromJson(
        {'id': 1, 'title': 'Faster', 'progress': 0, 'startValue': 48, 'targetValue': 24.0, 'currentValue': 48, 'unit': 'hours'});

    expect(down.isMeasured, isTrue);
    expect([60, 48, 36, 24.05, 24, 10].map(down.progressAt), [0, 0, 50, 99, 100, 100]);
    expect(KeyResult.fromJson({'id': 2, 'title': 'Plain', 'progress': 5}).isMeasured, isFalse);
  });

  test('numbers are read and written the way the language does', () {
    expect(['30,5', '30.5', '1.250,5', '-3', '', 'abc'].map(parseNumber), [30.5, 30.5, 1250.5, -3, null, null]);
    expect(editableNumber(30.5, 'tr'), '30,5');
    expect(editableNumber(48.0, 'en'), '48');
    expect(formatMeasure(1250.5, 'gün', 'tr'), '1.250,5 gün');
    expect(formatMeasure(68, '%', 'tr'), '%68');
    expect(formatMeasure(68, '%', 'en'), '68%');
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
