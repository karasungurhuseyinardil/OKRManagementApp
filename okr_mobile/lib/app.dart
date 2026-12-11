import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import 'core/access.dart';
import 'core/auth/auth_controller.dart';
import 'core/auth/session.dart';
import 'core/company_scope.dart';
import 'core/language.dart';
import 'core/theme.dart';
import 'features/admin/admin_screen.dart';
import 'features/auth/change_password_screen.dart';
import 'features/auth/forgot_password_screen.dart';
import 'features/auth/login_screen.dart';
import 'features/company/company_screens.dart';
import 'features/dashboard/dashboard_screen.dart';
import 'features/inbox/inbox_screens.dart';
import 'features/more/more_screen.dart';
import 'features/okrs/okr_screens.dart';
import 'features/org/org_tree_screen.dart';
import 'features/reports/report_screen.dart';
import 'features/shell/home_shell.dart';
import 'l10n/app_localizations.dart';
import 'routes.dart';

export 'routes.dart';

const _signedOutPages = {Routes.login, Routes.forgotPassword};

/// Whether the permissions allow a page. The API refuses the calls either
/// way; this keeps a notification link or a stale tab from opening a page
/// that could only show an error.
bool mayOpen(Session session, String location) {
  bool under(String route) => location == route || location.startsWith('$route/');

  if (under(Routes.team)) return canSeeTeam(session);
  if (under(Routes.orgTree)) return canSeeOrgTree(session);
  if (under(Routes.reports)) return canSeeReports(session);
  if (under(Routes.admin)) return canSeeAdmin(session);
  return true;
}

/// Where the auth state says the user belongs, or null to stay put.
String? redirectFor(AuthState auth, String location) {
  return switch (auth) {
    AuthRestoring() => location == Routes.splash ? null : Routes.splash,
    SignedOut() => _signedOutPages.contains(location) ? null : Routes.login,
    SignedIn(:final session) when session.mustChangePassword =>
      location == Routes.changePassword ? null : Routes.changePassword,
    SignedIn() when _signedOutPages.contains(location) || location == Routes.splash || location == Routes.changePassword =>
      Routes.dashboard,
    SignedIn(:final session) when !mayOpen(session, location) => Routes.dashboard,
    SignedIn() => null,
  };
}

final routerProvider = Provider<GoRouter>((ref) {
  // Another company means other people, objectives and lists: start the
  // navigation over rather than keep pages that belong to the old one.
  ref.watch(companyScopeProvider);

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
      GoRoute(path: Routes.forgotPassword, builder: (_, _) => const ForgotPasswordScreen()),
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
              path: Routes.more,
              builder: (_, _) => const MoreScreen(),
              routes: [
                GoRoute(
                  path: 'team',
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
                GoRoute(
                  path: 'company',
                  builder: (_, _) => const CompanyOkrsScreen(),
                  routes: [
                    GoRoute(
                      path: ':id',
                      builder: (_, state) =>
                          CompanyObjectiveScreen(id: int.tryParse(state.pathParameters['id'] ?? '') ?? 0),
                    ),
                  ],
                ),
                GoRoute(path: 'org', builder: (_, _) => const OrgTreeScreen()),
                GoRoute(path: 'reports', builder: (_, _) => const ReportScreen()),
                GoRoute(path: 'admin', builder: (_, _) => const AdminScreen()),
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
