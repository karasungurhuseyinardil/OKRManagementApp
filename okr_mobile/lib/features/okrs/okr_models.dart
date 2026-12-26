import '../../core/api/json.dart';

class Period {
  const Period({
    required this.id,
    required this.name,
    required this.startDate,
    required this.endDate,
    required this.isCurrent,
    required this.isClosed,
  });

  final int id;
  final String name;
  final DateTime startDate;
  final DateTime endDate;
  final bool isCurrent;

  /// Closed periods are read-only: the API refuses any change in them.
  final bool isClosed;

  factory Period.fromJson(Map<String, dynamic> json) => Period(
        id: asInt(json['id']),
        name: asText(json['name']),
        startDate: asDate(json['startDate']),
        endDate: asDate(json['endDate']),
        isCurrent: asBool(json['isCurrent']),
        isClosed: asBool(json['isClosed']),
      );
}

/// The seeded statuses, in the order the API created them.
enum ObjectiveStatus {
  inProgress,
  completed,
  cancelled;

  static ObjectiveStatus fromId(int id) => switch (id) {
        2 => completed,
        3 => cancelled,
        _ => inProgress,
      };
}

class KeyResult {
  const KeyResult({
    required this.id,
    required this.title,
    required this.targetDate,
    required this.progress,
    required this.weight,
    required this.isProgressDerived,
    this.startValue,
    this.targetValue,
    this.currentValue,
    this.unit,
  });

  final int id;
  final String title;
  final DateTime? targetDate;
  final int progress;
  final int weight;

  /// Someone holds this key result through an accepted suggestion; its
  /// progress comes from their objectives and cannot be entered by hand.
  final bool isProgressDerived;

  /// Set when it is measured in a [unit] of its own; without a target it is
  /// tracked as a plain percentage.
  final num? startValue;
  final num? targetValue;
  final num? currentValue;
  final String? unit;

  bool get isMeasured => targetValue != null;

  /// The progress [value] would mean, worked out as the API does: 100 only
  /// once the target is reached. Shown before saving.
  int progressAt(num value) {
    final start = startValue ?? 0;
    final share = (value - start) / ((targetValue ?? 0) - start);
    if (share.isNaN || share <= 0) return 0;
    return share >= 1 ? 100 : (share * 100).round().clamp(0, 99);
  }

  factory KeyResult.fromJson(Map<String, dynamic> json) => KeyResult(
        id: asInt(json['id']),
        title: asText(json['title']),
        targetDate: asDateOrNull(json['targetDate']),
        progress: asInt(json['progress']),
        weight: asInt(json['weight']),
        isProgressDerived: asBool(json['isProgressDerived']),
        startValue: asNumOrNull(json['startValue']),
        targetValue: asNumOrNull(json['targetValue']),
        currentValue: asNumOrNull(json['currentValue']),
        unit: json['unit'] as String?,
      );
}

class Objective {
  const Objective({
    required this.id,
    required this.periodId,
    required this.title,
    required this.weight,
    required this.progress,
    required this.status,
    required this.companyObjectiveTitle,
    required this.keyResults,
  });

  final int id;
  final int periodId;
  final String title;
  final int weight;
  final int progress;
  final ObjectiveStatus status;
  final String? companyObjectiveTitle;
  final List<KeyResult> keyResults;

  factory Objective.fromJson(Map<String, dynamic> json) {
    final company = asText(json['companyObjectiveTitle']);
    return Objective(
      id: asInt(json['id']),
      periodId: asInt(json['periodId']),
      title: asText(json['title']),
      weight: asInt(json['weight']),
      progress: asInt(json['progress']),
      status: ObjectiveStatus.fromId(asInt(json['statusId'])),
      companyObjectiveTitle: company.isEmpty ? null : company,
      keyResults: asList(json['keyResults']).map(KeyResult.fromJson).toList(),
    );
  }
}

/// One entry in a key result's progress history.
class CheckIn {
  const CheckIn({
    required this.id,
    required this.content,
    required this.startingRate,
    required this.endingRate,
    required this.author,
    required this.date,
    this.value,
  });

  final int id;
  final String content;
  final int startingRate;
  final int endingRate;
  final String author;
  final DateTime date;

  /// The measured value checked in; null on a percentage key result.
  final num? value;

  factory CheckIn.fromJson(Map<String, dynamic> json) => CheckIn(
        id: asInt(json['id']),
        content: asText(json['content']),
        startingRate: asInt(json['startingRate']),
        endingRate: asInt(json['endingRate']),
        author: asText(json['updatedByUserFullName']),
        date: asDate(json['updatedDate']),
        value: asNumOrNull(json['value']),
      );
}
