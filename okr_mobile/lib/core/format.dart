import 'package:intl/intl.dart';

/// A percentage the way the reader's language writes it: %40 in Turkish,
/// 40% in English. Same rule as the web app.
String formatPercent(Object value, String language) => language == 'tr' ? '%$value' : '$value%';

/// A short day and month, e.g. "5 Ara" / "5 Dec".
String formatShortDate(DateTime date, String language) => DateFormat.MMMd(language).format(date.toLocal());

/// A date with its year, e.g. "5 Ara 2026" / "Dec 5, 2026".
String formatDate(DateTime date, String language) => DateFormat.yMMMd(language).format(date.toLocal());

/// A date and time, for log entries.
String formatDateTime(DateTime date, String language) =>
    DateFormat.yMMMd(language).add_Hm().format(date.toLocal());
