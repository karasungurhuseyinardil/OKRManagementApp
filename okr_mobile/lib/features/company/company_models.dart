import '../../core/api/json.dart';
import '../okrs/okr_models.dart';

int _percent(Object? value) => value is num ? value.round() : 0;

/// A company-level objective that department objectives align to.
class CompanyObjective {
  const CompanyObjective({
    required this.id,
    required this.periodId,
    required this.title,
    required this.weight,
    required this.progress,
    required this.status,
    required this.isProgressDerived,
  });

  final int id;
  final int? periodId;
  final String title;
  final int weight;
  final int progress;
  final ObjectiveStatus status;

  /// Objectives are aligned to it, so its progress is theirs and cannot be
  /// entered by hand.
  final bool isProgressDerived;

  factory CompanyObjective.fromJson(Map<String, dynamic> json) => CompanyObjective(
        id: asInt(json['id']),
        periodId: asIntOrNull(json['periodId']),
        title: asText(json['title']),
        weight: asInt(json['weight']),
        progress: _percent(json['progress']),
        status: ObjectiveStatus.fromId(asInt(json['statusId'])),
        isProgressDerived: asBool(json['isProgressDerived']),
      );
}

/// An objective aligned to a company objective, as its detail lists them.
class AlignedObjective {
  const AlignedObjective({
    required this.id,
    required this.title,
    required this.progress,
    required this.status,
    required this.owner,
    required this.keyResultCount,
  });

  final int id;
  final String title;
  final int progress;
  final ObjectiveStatus status;
  final String? owner;
  final int keyResultCount;

  factory AlignedObjective.fromJson(Map<String, dynamic> json) {
    final owner = asText(json['createdByUserName']);
    return AlignedObjective(
      id: asInt(json['id']),
      title: asText(json['title']),
      progress: _percent(json['progress']),
      status: ObjectiveStatus.fromId(asInt(json['statusId'])),
      owner: owner.isEmpty ? null : owner,
      keyResultCount: json['keyResults'] is List ? (json['keyResults'] as List).length : 0,
    );
  }
}

class CompanyObjectiveDetail {
  const CompanyObjectiveDetail({
    required this.id,
    required this.title,
    required this.weight,
    required this.progress,
    required this.status,
    required this.objectives,
  });

  final int id;
  final String title;
  final int weight;
  final int progress;
  final ObjectiveStatus status;
  final List<AlignedObjective> objectives;

  factory CompanyObjectiveDetail.fromJson(Map<String, dynamic> json) => CompanyObjectiveDetail(
        id: asInt(json['id']),
        title: asText(json['title']),
        weight: asInt(json['weight']),
        progress: _percent(json['progress']),
        status: ObjectiveStatus.fromId(asInt(json['statusId'])),
        objectives: asList(json['okrObjectives']).map(AlignedObjective.fromJson).toList(),
      );
}

/// What a carry-over did: copied the unfinished, skipped what was already there.
typedef CarryOverResult = ({int copied, int skipped, String? message});
