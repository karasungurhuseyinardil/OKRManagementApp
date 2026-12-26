import 'package:intl/intl.dart';

/// A percentage the way the reader's language writes it: %40 in Turkish,
/// 40% in English. Same rule as the web app.
String formatPercent(Object value, String language) => language == 'tr' ? '%$value' : '$value%';

/// A measured value in its unit: "1.250 müşteri", "%68" / "68%".
String formatMeasure(num value, String? unit, String language) {
  final number = (NumberFormat.decimalPattern(language)..maximumFractionDigits = 4).format(value);
  if (unit == null || unit.isEmpty) return number;
  return unit == '%' ? formatPercent(number, language) : '$number $unit';
}

/// A value as someone would type it: no grouping, the language's decimal mark.
String editableNumber(num value, String language) {
  final text = value == value.roundToDouble() ? value.toStringAsFixed(0) : '$value';
  return language == 'tr' ? text.replaceAll('.', ',') : text;
}

/// Reads a typed number. A comma is the decimal mark wherever there is one -
/// that is what a Turkish keypad offers - and points beside it group digits.
num? parseNumber(String text) {
  final trimmed = text.trim();
  return num.tryParse(trimmed.contains(',') ? trimmed.replaceAll('.', '').replaceAll(',', '.') : trimmed);
}

/// A short day and month, e.g. "5 Ara" / "5 Dec".
String formatShortDate(DateTime date, String language) => DateFormat.MMMd(language).format(date.toLocal());

/// A date with its year, e.g. "5 Ara 2026" / "Dec 5, 2026".
String formatDate(DateTime date, String language) => DateFormat.yMMMd(language).format(date.toLocal());

/// A date and time, for log entries.
String formatDateTime(DateTime date, String language) =>
    DateFormat.yMMMd(language).add_Hm().format(date.toLocal());
