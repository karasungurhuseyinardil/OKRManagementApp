import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import 'core/auth/auth_controller.dart';
import 'core/language.dart';
import 'core/theme.dart';
import 'features/auth/change_password_screen.dart';
import 'features/auth/login_screen.dart';
import 'features/dashboard/dashboard_screen.dart';
import 'features/inbox/inbox_screens.dart';
import 'features/okrs/okr_screens.dart';
import 'features/shell/home_shell.dart';
import 'l10n/app_localizations.dart';

abstract final class Routes {
  static const splash = '/splash';
  static const login = '/login';
  static const changePassword = '/change-password';
  static const dashboard = '/';
  static const okrs = '/okrs';
  static const suggestions = '/suggestions';
  static const notifications = '/notifications';
  static const team = '/team';
}

/// Where the auth state says the user belongs, or null to stay put.
String? redirectFor(AuthState auth, String location) {
  return switch (auth) {
    AuthRestoring() => location == Routes.splash ? null : Routes.splash,
    SignedOut() => location == Routes.login ? null : Routes.login,
    SignedIn(:final session) when session.mustChangePassword =>
      location == Routes.changePassword ? null : Routes.changePassword,
    SignedIn() when location == Routes.login || location == Routes.splash || location == Routes.changePassword =>
      Routes.dashboard,
    SignedIn(:final session) when location.startsWith(Routes.team) && !canSeeTeam(session) => Routes.dashboard,
    SignedIn() => null,
  };
}

final routerProvider = Provider<GoRouter>((ref) {
  final auth = ValueNotifier<AuthState>(ref.read(authProvider));
  ref.listen(authProvider, (_, next) => auth.value = next);
  ref.onDispose(auth.dispose);

  return GoRouter(
    initialLocation: Routes.splash,
    refreshListenable: auth,
    redirect: (context, state) => redirectFor(auth.value, state.matchedLocation),
    routes: [
      GoRoute(
        path: Routes.splash,
        builder: (_, _) => const Scaffold(body: Center(child: CircularProgressIndicator())),
      ),
      GoRoute(path: Routes.login, builder: (_, _) => const LoginScreen()),
      GoRoute(path: Routes.changePassword, builder: (_, _) => const ChangePasswordScreen()),
      StatefulShellRoute.indexedStack(
        builder: (_, _, shell) => HomeShell(shell: shell),
        // Same order as Branch in home_shell.dart.
        branches: [
          StatefulShellBranch(routes: [GoRoute(path: Routes.dashboard, builder: (_, _) => const DashboardScreen())]),
          StatefulShellBranch(routes: [GoRoute(path: Routes.okrs, builder: (_, _) => const MyOkrsScreen())]),
          StatefulShellBranch(
            routes: [GoRoute(path: Routes.suggestions, builder: (_, _) => const SuggestionsScreen())],
          ),
          StatefulShellBranch(
            routes: [GoRoute(path: Routes.notifications, builder: (_, _) => const NotificationsScreen())],
          ),
          StatefulShellBranch(routes: [
            GoRoute(
              path: Routes.team,
              builder: (_, _) => const TeamScreen(),
              routes: [
                GoRoute(
                  path: ':userId',
                  builder: (_, state) => TeamMemberOkrsScreen(
                    userId: int.tryParse(state.pathParameters['userId'] ?? '') ?? 0,
                    name: state.uri.queryParameters['name'] ?? '',
                  ),
                ),
              ],
            ),
          ]),
        ],
      ),
    ],
  );
});

class OkrApp extends ConsumerWidget {
  const OkrApp({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final language = ref.watch(languageProvider);

    return MaterialApp.router(
      onGenerateTitle: (context) => AppLocalizations.of(context).appTitle,
      debugShowCheckedModeBanner: false,
      theme: buildTheme(),
      locale: Locale(language),
      supportedLocales: AppLocalizations.supportedLocales,
      localizationsDelegates: AppLocalizations.localizationsDelegates,
      routerConfig: ref.watch(routerProvider),
    );
  }
}
