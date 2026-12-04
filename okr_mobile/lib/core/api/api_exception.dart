import 'package:dio/dio.dart';

/// A failed API call, reduced to what a screen needs: the status, and the
/// sentence the API wrote in the language the request asked for.
class ApiException implements Exception {
  const ApiException({this.statusCode, this.message, this.isNetwork = false});

  final int? statusCode;

  /// Already localized by the API. Null when there was no answer to read.
  final String? message;

  /// The server could not be reached at all.
  final bool isNetwork;

  bool get isForbidden => statusCode == 403;
  bool get isUnauthorized => statusCode == 401;

  factory ApiException.from(Object error) {
    if (error is ApiException) {
      return error;
    }
    if (error is DioException) {
      final response = error.response;
      if (response == null) {
        return const ApiException(isNetwork: true);
      }
      final data = response.data;
      final message = data is Map && data['message'] is String ? data['message'] as String : null;
      return ApiException(statusCode: response.statusCode, message: message);
    }
    return const ApiException();
  }

  @override
  String toString() => 'ApiException($statusCode, $message)';
}
