import 'package:dio/dio.dart';

import '../company_scope.dart';

/// Signs every request and, when the API answers 401, trades the refresh
/// token for a new pair once and replays the request.
///
/// The refresh token is single use, so concurrent 401s must not each spend
/// it: they all wait on the same refresh. A request that was sent with a
/// token that has since been replaced is replayed without refreshing again.
class AuthInterceptor extends Interceptor {
  AuthInterceptor(
    this._dio, {
    required this.accessToken,
    required this.refresh,
    required this.language,
    this.companyId,
  });

  final Dio _dio;

  /// The token to send now, or null when signed out.
  final String? Function() accessToken;

  /// Spends the refresh token. True when a new access token is in place.
  final Future<bool> Function() refresh;

  /// The API words its messages in this language.
  final String Function() language;

  /// The company an administrator narrowed the view to, or null for all.
  final int? Function()? companyId;

  static const _retriedKey = 'auth_retried';

  Future<bool>? _refreshing;

  @override
  void onRequest(RequestOptions options, RequestInterceptorHandler handler) {
    options.headers['Accept-Language'] = language();
    final token = accessToken();
    if (token != null) {
      options.headers['Authorization'] = 'Bearer $token';
    }
    final company = companyId?.call();
    if (company != null) {
      options.headers[companyHeader] = '$company';
    }
    handler.next(options);
  }

  @override
  Future<void> onError(DioException err, ErrorInterceptorHandler handler) async {
    final options = err.requestOptions;
    if (err.response?.statusCode != 401 || options.extra[_retriedKey] == true) {
      return handler.next(err);
    }

    final sentWith = options.headers['Authorization'];
    final current = accessToken();
    final alreadyReplaced = current != null && sentWith != 'Bearer $current';

    final ok = alreadyReplaced || await _refreshOnce();
    if (!ok) {
      return handler.next(err);
    }

    options.extra[_retriedKey] = true;
    try {
      handler.resolve(await _dio.fetch<dynamic>(options));
    } on DioException catch (retryError) {
      handler.next(retryError);
    }
  }

  Future<bool> _refreshOnce() {
    return _refreshing ??= refresh().whenComplete(() => _refreshing = null);
  }
}
