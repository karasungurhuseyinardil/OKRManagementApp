import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';

/// The header that narrows an administrator's requests to one company.
const companyHeader = 'X-Company-Id';

/// The company an administrator is looking at: null for all of them.
///
/// Everyone else always works inside their own company and the API ignores the
/// header for them, so only an administrator is offered the choice. Picking a
/// company rebuilds the API client, and with it every list and the navigation,
/// as the web reloads the page.
class CompanyScopeController extends Notifier<int?> {
  static const _key = 'okr_company_id';
  final _storage = const FlutterSecureStorage();

  late Future<void> _loaded;

  /// Completes once the stored choice is in place, so the first requests after
  /// start-up already go to the right company.
  Future<void> get loaded => _loaded;

  @override
  int? build() {
    _loaded = _loadStored();
    return null;
  }

  Future<void> _loadStored() async {
    try {
      final stored = int.tryParse(await _storage.read(key: _key) ?? '');
      if (stored != null && stored > 0 && ref.mounted) {
        state = stored;
      }
    } catch (_) {
      // Nothing stored: start with every company.
    }
  }

  /// Null goes back to all companies.
  Future<void> set(int? companyId) async {
    final value = companyId != null && companyId > 0 ? companyId : null;
    if (value == state) return;
    state = value;
    try {
      if (value == null) {
        await _storage.delete(key: _key);
      } else {
        await _storage.write(key: _key, value: '$value');
      }
    } catch (_) {
      // Remembering is a nicety; the choice already applies.
    }
  }
}

final companyScopeProvider = NotifierProvider<CompanyScopeController, int?>(CompanyScopeController.new);
