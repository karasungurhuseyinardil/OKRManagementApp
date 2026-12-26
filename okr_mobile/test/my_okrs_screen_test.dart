import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:okr_mobile/core/auth/auth_controller.dart';
import 'package:okr_mobile/features/okrs/okr_models.dart';
import 'package:okr_mobile/features/okrs/okr_providers.dart';
import 'package:okr_mobile/features/okrs/okr_screens.dart';
import 'package:okr_mobile/l10n/app_localizations.dart';

import 'routing_test.dart' show session;

class _SignedInAuth extends AuthController {
  @override
  AuthState build() => SignedIn(session());
}

class FakeOkrRepository extends OkrRepository {
  FakeOkrRepository({this.closed = false, this.derived = false, this.measured = false}) : super(Dio());

  final bool closed;
  final bool derived;
  final bool measured;
  final updates = <Map<String, Object?>>[];
  int progress = 40;

  @override
  Future<List<Period>> periods() async => [
        Period.fromJson({'id': 2, 'name': '2026-Q4', 'isCurrent': true, 'isClosed': closed}),
      ];

  @override
  Future<List<Objective>> objectives(int userId, int periodId) async => [
        Objective.fromJson({
          'id': 5,
          'periodId': periodId,
          'title': 'Frontend training',
          'weight': 25,
          'progress': progress,
          'statusId': 1,
          'keyResults': [
            {
              'id': 10,
              'title': 'Three projects',
              'progress': progress,
              'weight': 1,
              'isProgressDerived': derived,
              if (measured) ...{'startValue': 0, 'targetValue': 50, 'currentValue': 20, 'unit': 'projects'},
            },
          ],
        }),
      ];

  @override
  Future<List<CheckIn>> history(int keyResultId) async => const [];

  @override
  Future<void> checkIn({required int keyResultId, int? progress, num? value, String note = ''}) async {
    updates.add({'keyResultId': keyResultId, 'progress': ?progress, 'value': ?value, 'note': note});
    this.progress = progress ?? this.progress;
  }
}

Future<void> pump(WidgetTester tester, FakeOkrRepository repository) async {
  await tester.binding.setSurfaceSize(const Size(420, 1400));
  addTearDown(() => tester.binding.setSurfaceSize(null));

  await tester.pumpWidget(ProviderScope(
    retry: (_, _) => null,
    overrides: [
      authProvider.overrideWith(_SignedInAuth.new),
      okrRepositoryProvider.overrideWithValue(repository),
    ],
    child: const MaterialApp(
      locale: Locale('en'),
      localizationsDelegates: AppLocalizations.localizationsDelegates,
      supportedLocales: AppLocalizations.supportedLocales,
      home: MyOkrsScreen(),
    ),
  ));
  await tester.pumpAndSettle();
}

void main() {
  testWidgets('progress entry saves the move with a default note and refreshes the list', (tester) async {
    final repository = FakeOkrRepository();
    await pump(tester, repository);

    expect(find.text('Frontend training'), findsOneWidget);
    await tester.tap(find.text('Three projects'));
    await tester.pumpAndSettle();

    // Nothing changed yet, so nothing to save.
    final save = find.widgetWithText(FilledButton, 'Save');
    expect(tester.widget<FilledButton>(save).onPressed, isNull);

    await tester.tap(find.widgetWithText(ActionChip, '+10'));
    await tester.tap(find.widgetWithText(ActionChip, '+5'));
    await tester.pumpAndSettle();
    await tester.tap(save);
    await tester.pumpAndSettle();

    expect(repository.updates.single, {
      'keyResultId': 10,
      'progress': 55,
      // Empty: the API words the entry from the figure it holds.
      'note': '',
    });
    expect(find.text('Progress saved.'), findsOneWidget);

    // The list behind the sheet read the new figure again.
    Navigator.of(tester.element(find.text('Update progress'))).pop();
    await tester.pumpAndSettle();
    expect(find.text('55%'), findsWidgets);
  });

  testWidgets('a measured key result asks for its value and shows what it would mean', (tester) async {
    final repository = FakeOkrRepository(measured: true);
    await pump(tester, repository);

    expect(find.text('20 projects / 50 projects'), findsOneWidget);
    await tester.tap(find.text('Three projects'));
    await tester.pumpAndSettle();

    expect(find.byType(Slider), findsNothing);
    final save = find.widgetWithText(FilledButton, 'Save');
    expect(tester.widget<FilledButton>(save).onPressed, isNull);

    await tester.enterText(find.byKey(const Key('measure-value')), 'soon');
    await tester.pumpAndSettle();
    expect(tester.widget<FilledButton>(save).onPressed, isNull);

    await tester.enterText(find.byKey(const Key('measure-value')), '30,5');
    await tester.pumpAndSettle();
    expect(find.text('61%'), findsOneWidget);

    await tester.tap(save);
    await tester.pumpAndSettle();
    expect(repository.updates.single, {'keyResultId': 10, 'value': 30.5, 'note': ''});
    expect(tester.widget<FilledButton>(save).onPressed, isNull);
  });

  testWidgets('a closed period offers no progress entry', (tester) async {
    await pump(tester, FakeOkrRepository(closed: true));

    expect(find.text('2026-Q4 is closed: objectives are read-only.'), findsOneWidget);
    await tester.tap(find.text('Three projects'));
    await tester.pumpAndSettle();

    expect(find.text('Update progress'), findsNothing);
    expect(find.text('History'), findsOneWidget);
  });

  testWidgets('derived progress is explained, not editable', (tester) async {
    await pump(tester, FakeOkrRepository(derived: true));

    await tester.tap(find.text('Three projects'));
    await tester.pumpAndSettle();

    expect(find.text('Progress comes from the people who took this on.'), findsOneWidget);
    expect(find.byType(Slider), findsNothing);
  });
}
