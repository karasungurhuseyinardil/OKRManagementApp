import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:okr_mobile/core/auth/auth_controller.dart';
import 'package:okr_mobile/core/auth/session.dart';
import 'package:okr_mobile/features/more/more_screen.dart';
import 'package:okr_mobile/l10n/app_localizations.dart';

import 'routing_test.dart' show session;

Future<void> pumpMore(WidgetTester tester, Session signedIn) async {
  await tester.pumpWidget(ProviderScope(
    overrides: [authProvider.overrideWith(() => _Auth(signedIn))],
    child: const MaterialApp(
      locale: Locale('en'),
      localizationsDelegates: AppLocalizations.localizationsDelegates,
      supportedLocales: AppLocalizations.supportedLocales,
      home: MoreScreen(),
    ),
  ));
  await tester.pump();
}

class _Auth extends AuthController {
  _Auth(this.signedIn);

  final Session signedIn;

  @override
  AuthState build() => SignedIn(signedIn);
}

void main() {
  testWidgets('a plain user sees only the company objectives', (tester) async {
    await pumpMore(tester, session());

    expect(find.text('Company OKRs'), findsOneWidget);
    expect(find.text('Team'), findsNothing);
    expect(find.text('Organization chart'), findsNothing);
    expect(find.text('Reports'), findsNothing);
    expect(find.text('Admin'), findsNothing);
  });

  testWidgets('each page shows with its permission', (tester) async {
    await pumpMore(
      tester,
      session(permissions: {'OrganizationTree.View', 'Reports.View', 'Periods.View'}),
    );

    expect(find.text('Team'), findsOneWidget);
    expect(find.text('Organization chart'), findsOneWidget);
    expect(find.text('Reports'), findsOneWidget);
    expect(find.text('Admin'), findsOneWidget);
  });
}
