import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import 'app.dart';
import 'core/api/api_exception.dart';

void main() {
  runApp(
    ProviderScope(
      retry: retryPolicy,
      child: const OkrApp(),
    ),
  );
}

/// Riverpod retries failed providers by default. Only an unreachable server
/// is worth trying again on its own; an answer such as 403 will not change.
Duration? retryPolicy(int retryCount, Object error) {
  if (retryCount >= 3) return null;
  if (ApiException.from(error).isNetwork) {
    return Duration(seconds: 2 << retryCount);
  }
  return null;
}
