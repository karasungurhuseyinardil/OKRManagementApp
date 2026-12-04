import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:okr_mobile/core/api/api_exception.dart';
import 'package:okr_mobile/core/auth/auth_controller.dart';
import 'package:okr_mobile/features/dashboard/dashboard_models.dart';
import 'package:okr_mobile/features/dashboard/dashboard_providers.dart';
import 'package:okr_mobile/features/dashboard/dashboard_screen.dart';
import 'package:okr_mobile/l10n/app_localizations.dart';

import 'routing_test.dart' show session;

class _SignedInAuth extends AuthController {
  _SignedInAuth(this.permissions);
  final Set<String> permissions;

  @override
  AuthState build() => SignedIn(session(permissions: permissions));
}

class FakeRepository extends DashboardRepository {
  FakeRepository(this.answer) : super(Dio());
  final Future<DashboardData> Function(DashboardScope scope) answer;
  final scopes = <DashboardScope>[];

  @override
  Future<DashboardData> load(DashboardScope scope) {
    scopes.add(scope);
    return answer(scope);
  }
}

DashboardData sample(DashboardScope scope) => DashboardData(
      summary: DashboardSummary.fromJson({
        'scope': scope.wire,
        'periodName': '2026-Q4',
        'elapsedPercent': 72,
        'objectiveCount': 9,
        'keyResultCount': 21,
        'averageProgress': 48,
        'expectedProgress': 70,
        'health': {'onTrack': 3, 'atRisk': 2, 'offTrack': 1},
        'dueSoonCount': 4,
      }),
      trend: [
        TrendPoint(date: DateTime(2026, 10, 1), expected: 0, actual: 0),
        TrendPoint(date: DateTime(2026, 11, 1), expected: 33, actual: 20),
        TrendPoint(date: DateTime(2026, 12, 31), expected: 100),
      ],
      attention: DashboardAttention.fromJson({
        'behind': [
          {
            'keyResultId': 4,
            'title': 'Security audit',
            'objectiveTitle': 'Raise security standards',
            'ownerName': 'Admin User',
            'progress': 30,
            'expected': 72,
            'health': 'offTrack',
            'daysLeft': -2,
          },
        ],
        'dueSoon': <Object>[],
      }),
    );

Future<FakeRepository> pump(
  WidgetTester tester, {
  Set<String> permissions = const {},
  Future<DashboardData> Function(DashboardScope)? answer,
}) async {
  final repository = FakeRepository(answer ?? (scope) async => sample(scope));
  await tester.binding.setSurfaceSize(const Size(420, 2400));
  addTearDown(() => tester.binding.setSurfaceSize(null));

  await tester.pumpWidget(ProviderScope(
    retry: (_, _) => null,
    overrides: [
      authProvider.overrideWith(() => _SignedInAuth(permissions)),
      dashboardRepositoryProvider.overrideWithValue(repository),
    ],
    child: const MaterialApp(
      locale: Locale('en'),
      localizationsDelegates: AppLocalizations.localizationsDelegates,
      supportedLocales: AppLocalizations.supportedLocales,
      home: DashboardScreen(),
    ),
  ));
  await tester.pumpAndSettle();
  return repository;
}

void main() {
  testWidgets('shows the numbers the API gave', (tester) async {
    await pump(tester);

    expect(find.text('2026-Q4: 72% of the period has passed'), findsOneWidget);
    expect(find.text('48%'), findsOneWidget);
    expect(find.text('Expected by now: 70%'), findsOneWidget);
    expect(find.text('21 key results'), findsOneWidget);
    expect(find.text('Security audit'), findsOneWidget);
    expect(find.text('2 days overdue'), findsOneWidget);
    expect(find.text('Nothing falls due this week.'), findsOneWidget);

    // The health bar draws a visible segment per state present, in proportion.
    final onTrack = tester.getSize(find.byKey(const ValueKey('health-segment-onTrack')));
    final atRisk = tester.getSize(find.byKey(const ValueKey('health-segment-atRisk')));
    expect(onTrack.height, 14);
    expect(onTrack.width, greaterThan(atRisk.width));
    expect(find.byKey(const ValueKey('health-segment-completed')), findsNothing);
  });

  testWidgets('without extra permissions there is no scope switch', (tester) async {
    await pump(tester);
    expect(find.byType(ChoiceChip), findsNothing);
  });

  testWidgets('switching scope asks the API for that scope', (tester) async {
    final repository = await pump(tester, permissions: {'Reports.View'});

    await tester.tap(find.text('Company'));
    await tester.pumpAndSettle();

    expect(repository.scopes, [DashboardScope.me, DashboardScope.company]);
  });

  testWidgets('a refusal is explained, not retried', (tester) async {
    await pump(tester, answer: (_) async => throw const ApiException(statusCode: 403));

    expect(find.text('You are not allowed to open this view.'), findsOneWidget);
    expect(find.text('Try again'), findsNothing);
  });

  testWidgets('an unreachable server offers to try again', (tester) async {
    await pump(tester, answer: (_) async => throw const ApiException(isNetwork: true));

    expect(find.textContaining('Cannot reach the server'), findsOneWidget);
    expect(find.text('Try again'), findsOneWidget);
  });
}
