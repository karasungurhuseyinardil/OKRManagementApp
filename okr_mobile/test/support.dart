import 'dart:convert';
import 'dart:typed_data';

import 'package:dio/dio.dart';

/// A JWT with the given claims. The signature is not checked by the client.
String fakeToken(Map<String, dynamic> claims) {
  String part(Object value) => base64Url.encode(utf8.encode(jsonEncode(value))).replaceAll('=', '');
  return '${part({'alg': 'HS256', 'typ': 'JWT'})}.${part(claims)}.signature';
}

typedef Handler = ResponseBody Function(RequestOptions options);

/// Answers dio requests from a function instead of the network.
class FakeAdapter implements HttpClientAdapter {
  FakeAdapter(this.handler);

  final Handler handler;
  final List<RequestOptions> requests = [];

  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<Uint8List>? requestStream,
    Future<void>? cancelFuture,
  ) async {
    requests.add(options);
    // Let concurrent requests overlap, as they would on a real network.
    await Future<void>.delayed(const Duration(milliseconds: 5));
    return handler(options);
  }

  @override
  void close({bool force = false}) {}
}

ResponseBody json(int status, Object body) => ResponseBody.fromString(
      jsonEncode(body),
      status,
      headers: {
        Headers.contentTypeHeader: [Headers.jsonContentType],
      },
    );
