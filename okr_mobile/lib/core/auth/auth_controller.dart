import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../api/api_exception.dart';
import '../api/auth_interceptor.dart';
import '../company_scope.dart';
import '../config.dart';
import '../language.dart';
import 'session.dart';
import 'token_store.dart';

/// Why the user is looking at the sign-in screen, so it can say so.
enum SignOutReason { none, expired, passwordChanged }

sealed class AuthState {
  const AuthState();
}

/// Still reading stored tokens at start-up.
class AuthRestoring extends AuthState {
  const AuthRestoring();
}

class SignedOut extends AuthState {
  const SignedOut([this.reason = SignOutReason.none]);
  final SignOutReason reason;
}

class SignedIn extends AuthState {
  const SignedIn(this.session);
  final Session session;
}

final tokenStoreProvider = Provider<TokenStore>((ref) => SecureTokenStore());

/// For the calls that mint and spend tokens. Deliberately without the auth
/// interceptor: a failed sign-in must not trigger a refresh.
final authDioProvider = Provider<Dio>((ref) {
  final dio = Dio(BaseOptions(baseUrl: apiBaseUrl(), connectTimeout: const Duration(seconds: 10)));
  dio.interceptors.add(InterceptorsWrapper(onRequest: (options, handler) {
    options.headers['Accept-Language'] = ref.read(languageProvider);
    handler.next(options);
  }));
  return dio;
});

/// For everything else: signed, and refreshed on 401.
///
/// Rebuilt when an administrator picks another company, so every repository
/// and list built on it starts over in the new company.
final apiDioProvider = Provider<Dio>((ref) {
  final company = ref.watch(companyScopeProvider);
  final dio = Dio(BaseOptions(baseUrl: apiBaseUrl(), connectTimeout: const Duration(seconds: 10)));
  dio.interceptors.add(AuthInterceptor(
    dio,
    accessToken: () => ref.read(authProvider.notifier).accessToken,
    refresh: () => ref.read(authProvider.notifier).refresh(),
    language: () => ref.read(languageProvider),
    companyId: () => company,
  ));
  return dio;
});

final authProvider = NotifierProvider<AuthController, AuthState>(AuthController.new);

class AuthController extends Notifier<AuthState> {
  StoredTokens? _tokens;

  TokenStore get _store => ref.read(tokenStoreProvider);
  Dio get _authDio => ref.read(authDioProvider);

  String? get accessToken => _tokens?.accessToken;

  @override
  AuthState build() {
    _restore();
    return const AuthRestoring();
  }

  Future<void> _restore() async {
    // The first requests must already carry the administrator's company.
    await ref.read(companyScopeProvider.notifier).loaded;

    StoredTokens? stored;
    try {
      stored = await _store.read();
    } catch (_) {
      stored = null;
    }

    final session = _sessionFrom(stored);
    if (stored == null || session == null) {
      await _forget();
      state = const SignedOut();
      return;
    }

    // The access token may have expired meanwhile; the first call refreshes it.
    _tokens = stored;
    state = SignedIn(session);
  }

  /// Throws [ApiException] when the API refuses, with its own wording.
  Future<void> login(String email, String password) async {
    try {
      final response = await _authDio.post<Map<String, dynamic>>(
        'Auth/login',
        data: {'email': email.trim(), 'password': password},
      );
      await _accept(response.data);
    } catch (error) {
      throw ApiException.from(error);
    }
  }

  /// Spends the refresh token for a new pair. False when there is none or the
  /// API turned it down, in which case the session is over.
  Future<bool> refresh() async {
    final refreshToken = _tokens?.refreshToken;
    if (refreshToken == null) {
      return false;
    }

    try {
      final response = await _authDio.post<Map<String, dynamic>>(
        'Auth/refresh',
        data: {'refreshToken': refreshToken},
      );
      await _accept(response.data);
      return true;
    } on DioException catch (error) {
      if (error.response != null) {
        await _endSession(SignOutReason.expired);
      }
      return false;
    } on FormatException {
      await _endSession(SignOutReason.expired);
      return false;
    }
  }

  /// Succeeding revokes every token the user holds, so they sign in again.
  Future<void> changePassword(String currentPassword, String newPassword) async {
    try {
      await ref.read(apiDioProvider).post<dynamic>(
        'Auth/change-password',
        data: {'currentPassword': currentPassword, 'newPassword': newPassword},
      );
    } catch (error) {
      throw ApiException.from(error);
    }
    await _endSession(SignOutReason.passwordChanged);
  }

  Future<void> logout() async {
    final refreshToken = _tokens?.refreshToken;
    await _endSession(SignOutReason.none);
    if (refreshToken != null) {
      try {
        await _authDio.post<dynamic>('Auth/logout', data: {'refreshToken': refreshToken});
      } catch (_) {
        // The token is gone from this device either way.
      }
    }
  }

  Future<void> _accept(Map<String, dynamic>? data) async {
    final access = data?['token'];
    final refresh = data?['refreshToken'];
    if (access is! String || refresh is! String) {
      throw const FormatException('No tokens in the answer');
    }

    final tokens = StoredTokens(accessToken: access, refreshToken: refresh);
    final session = Session.fromToken(access);
    _tokens = tokens;
    await _store.write(tokens);
    state = SignedIn(session);
  }

  Future<void> _endSession(SignOutReason reason) async {
    await _forget();
    // The next person to sign in starts in their own company, or in all.
    await ref.read(companyScopeProvider.notifier).set(null);
    state = SignedOut(reason);
  }

  Future<void> _forget() async {
    _tokens = null;
    try {
      await _store.clear();
    } catch (_) {
      // Nothing stored to clear.
    }
  }

  static Session? _sessionFrom(StoredTokens? tokens) {
    if (tokens == null) {
      return null;
    }
    try {
      return Session.fromToken(tokens.accessToken);
    } on FormatException {
      return null;
    }
  }
}
