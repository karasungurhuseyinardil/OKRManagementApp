/// Lenient readers for API JSON: a missing or odd field becomes a neutral
/// value instead of a crash, so a new server field never breaks old clients.
library;

int asInt(Object? value) => value is num ? value.toInt() : 0;

int? asIntOrNull(Object? value) => value is num ? value.toInt() : null;

num? asNumOrNull(Object? value) => value is num ? value : null;

String asText(Object? value) => value?.toString() ?? '';

bool asBool(Object? value) => value == true;

DateTime asDate(Object? value) => DateTime.tryParse(asText(value)) ?? DateTime.fromMillisecondsSinceEpoch(0);

DateTime? asDateOrNull(Object? value) => value == null ? null : DateTime.tryParse(asText(value));

List<Map<String, dynamic>> asList(Object? value) =>
    value is List ? value.whereType<Map<String, dynamic>>().toList() : const [];

/// `HandleResult` endpoints wrap their payload as `{ message, data }`;
/// `HandleData` ones send it bare. This reads either.
Object? unwrap(Object? body) => body is Map<String, dynamic> && body.containsKey('data') ? body['data'] : body;
