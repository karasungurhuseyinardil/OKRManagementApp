import 'dart:async';

import 'package:flutter/material.dart';

import '../../core/theme.dart';
import '../../core/widgets.dart';
import '../../l10n/app_localizations.dart';
import 'admin_models.dart';

/// Tells a [PagedSearchList] to start over, after a change to what it lists.
class PagedListController extends ChangeNotifier {
  void reload() => notifyListeners();
}

/// A searchable list that loads a page at a time, as the API serves it.
class PagedSearchList<T> extends StatefulWidget {
  const PagedSearchList({
    super.key,
    required this.load,
    required this.item,
    required this.empty,
    this.controller,
    this.bottomPadding = 32,
  });

  final Future<PageOf<T>> Function(String search, int page) load;
  final Widget Function(T item) item;
  final Widget empty;
  final PagedListController? controller;
  final double bottomPadding;

  @override
  State<PagedSearchList<T>> createState() => _PagedSearchListState<T>();
}

class _PagedSearchListState<T> extends State<PagedSearchList<T>> {
  final _search = TextEditingController();
  final _items = <T>[];
  Timer? _debounce;
  int _page = 0;
  int _total = 0;
  bool _loading = false;
  Object? _error;

  /// Answers to an older search or reload are dropped when they arrive late.
  int _generation = 0;

  @override
  void initState() {
    super.initState();
    widget.controller?.addListener(_reload);
    _reload();
  }

  @override
  void didUpdateWidget(covariant PagedSearchList<T> oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (oldWidget.controller != widget.controller) {
      oldWidget.controller?.removeListener(_reload);
      widget.controller?.addListener(_reload);
    }
  }

  @override
  void dispose() {
    widget.controller?.removeListener(_reload);
    _debounce?.cancel();
    _search.dispose();
    super.dispose();
  }

  Future<void> _reload() => _fetch(reset: true);

  Future<void> _fetch({required bool reset}) async {
    final generation = reset ? ++_generation : _generation;
    final page = reset ? 1 : _page + 1;
    setState(() {
      _loading = true;
      _error = null;
    });

    try {
      final result = await widget.load(_search.text, page);
      if (!mounted || generation != _generation) return;
      setState(() {
        if (reset) _items.clear();
        _items.addAll(result.items);
        _page = page;
        _total = result.totalCount;
      });
    } catch (error) {
      if (mounted && generation == _generation) setState(() => _error = error);
    } finally {
      if (mounted && generation == _generation) setState(() => _loading = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final hasMore = _items.length < _total;

    return RefreshIndicator(
      onRefresh: _reload,
      child: ListView(
        padding: EdgeInsets.fromLTRB(16, 12, 16, widget.bottomPadding),
        physics: const AlwaysScrollableScrollPhysics(),
        children: [
          TextField(
            controller: _search,
            decoration: InputDecoration(
              hintText: l10n.search,
              isDense: true,
              prefixIcon: const Icon(Icons.search, size: 20),
            ),
            textInputAction: TextInputAction.search,
            onChanged: (_) {
              _debounce?.cancel();
              _debounce = Timer(const Duration(milliseconds: 350), _reload);
            },
          ),
          const SizedBox(height: 12),
          if (_items.isEmpty && _error != null)
            ErrorView(error: _error!, onRetry: _reload)
          else if (_items.isEmpty && _loading)
            const LoadingView()
          else if (_items.isEmpty)
            widget.empty
          else ...[
            Padding(
              padding: const EdgeInsets.only(bottom: 8),
              child: Text(l10n.shownOf(_items.length, _total),
                  style: const TextStyle(fontSize: 12, color: AppColors.textMuted)),
            ),
            for (final entry in _items)
              Padding(padding: const EdgeInsets.only(bottom: 10), child: widget.item(entry)),
            if (hasMore)
              Center(
                child: _loading
                    ? const Padding(padding: EdgeInsets.all(12), child: CircularProgressIndicator())
                    : OutlinedButton(onPressed: () => _fetch(reset: false), child: Text(l10n.loadMore)),
              ),
          ],
        ],
      ),
    );
  }
}
