import 'package:flutter/foundation.dart';

/// Where the API lives. Pass `--dart-define=API_BASE_URL=https://host/api/`
/// for anything but a local run.
///
/// The local default is the API's dev port. An Android emulator reaches the
/// host machine at 10.0.2.2, not at localhost.
String apiBaseUrl() {
  const configured = String.fromEnvironment('API_BASE_URL');
  final url = configured.isNotEmpty
      ? configured
      : (!kIsWeb && defaultTargetPlatform == TargetPlatform.android)
          ? 'http://10.0.2.2:5180/api/'
          : 'http://localhost:5180/api/';

  // Dio appends the request path to this, so it must end in a slash.
  return url.endsWith('/') ? url : '$url/';
}
