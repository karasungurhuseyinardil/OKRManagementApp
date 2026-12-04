import 'dart:ui';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';

const supportedLanguages = ['tr', 'en'];

/// The language the app speaks and asks the API to answer in. Starts from the
/// device language and remembers the user's own choice.
class LanguageController extends Notifier<String> {
  static const _key = 'okr_language';
  final _storage = const FlutterSecureStorage();

  @override
  String build() {
    _loadStored();
    final device = PlatformDispatcher.instance.locale.languageCode;
    return supportedLanguages.contains(device) ? device : 'tr';
  }

  Future<void> _loadStored() async {
    try {
      final stored = await _storage.read(key: _key);
      if (stored != null && supportedLanguages.contains(stored) && ref.mounted) {
        state = stored;
      }
    } catch (_) {
      // No stored choice to restore: keep the device language.
    }
  }

  Future<void> set(String language) async {
    if (!supportedLanguages.contains(language)) {
      return;
    }
    state = language;
    try {
      await _storage.write(key: _key, value: language);
    } catch (_) {
      // Remembering is a nicety; the choice already applies.
    }
  }
}

final languageProvider = NotifierProvider<LanguageController, String>(LanguageController.new);
