import 'dart:convert';

import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:okr_mobile/core/auth/auth_controller.dart';
import 'package:okr_mobile/features/auth/forgot_password_screen.dart';
import 'package:okr_mobile/l10n/app_localizations.dart';

import 'support.dart';

Future<FakeAdapter> pumpForgot(WidgetTester tester, Handler handler) async {
  final adapter = FakeAdapter(handler);
  final dio = Dio(BaseOptions(baseUrl: 'http://api.test/'))..httpClientAdapter = adapter;

  await tester.pumpWidget(ProviderScope(
    overrides: [
      authProvider.overrideWith(_SignedOutAuth.new),
      authDioProvider.overrideWithValue(dio),
    ],
    child: const MaterialApp(
      locale: Locale('en'),
      localizationsDelegates: AppLocalizations.localizationsDelegates,
      supportedLocales: AppLocalizations.supportedLocales,
      home: ForgotPasswordScreen(),
    ),
  ));
  return adapter;
}

class _SignedOutAuth extends AuthController {
  @override
  AuthState build() => const SignedOut();
}

void main() {
  testWidgets('asks for a link and shows the API answer', (tester) async {
    final adapter = await pumpForgot(
      tester,
      (_) => json(200, {'message': 'If the address has an account, a link is on its way.'}),
    );

    await tester.enterText(find.byType(TextFormField), '  ada@example.com ');
    await tester.tap(find.text('Send link'));
    await tester.pumpAndSettle();

    final request = adapter.requests.single;
    expect(request.path, 'Auth/forgot-password');
    expect(jsonDecode(jsonEncode(request.data)), {'email': 'ada@example.com'});
    expect(find.text('If the address has an account, a link is on its way.'), findsOneWidget);
    expect(find.text('Back to sign in'), findsOneWidget);
  });

  testWidgets('says why when the API refuses', (tester) async {
    await pumpForgot(tester, (_) => json(429, {'message': 'Too many requests.'}));

    await tester.enterText(find.byType(TextFormField), 'ada@example.com');
    await tester.tap(find.text('Send link'));
    await tester.pumpAndSettle();

    expect(find.text('Too many requests.'), findsOneWidget);
    expect(find.text('Send link'), findsOneWidget);
  });

  testWidgets('does not send an address that cannot be one', (tester) async {
    final adapter = await pumpForgot(tester, (_) => json(200, {}));

    await tester.enterText(find.byType(TextFormField), 'not-an-address');
    await tester.tap(find.text('Send link'));
    await tester.pumpAndSettle();

    expect(adapter.requests, isEmpty);
    expect(find.text('Enter a valid email address'), findsOneWidget);
  });
}
