/// The dashboard API's answers. Health and scope travel as the API's own
/// strings, so a value this client does not know yet still parses.
library;

enum DashboardScope {
  me('me'),
  team('team'),
  department('department'),
  company('company');

  const DashboardScope(this.wire);
  final String wire;

  static DashboardScope fromWire(String? value) =>
      values.firstWhere((scope) => scope.wire == value, orElse: () => me);
}

/// Fixed order: the health bar and its legend list them like this.
enum Health {
  completed('completed'),
  onTrack('onTrack'),
  atRisk('atRisk'),
  offTrack('offTrack'),
  cancelled('cancelled');

  const Health(this.wire);
  final String wire;

  static Health fromWire(String? value) =>
      values.firstWhere((health) => health.wire == value, orElse: () => onTrack);
}

int _int(Object? value) => value is num ? value.toInt() : 0;
int? _intOrNull(Object? value) => value is num ? value.toInt() : null;
String _text(Object? value) => value?.toString() ?? '';
DateTime _date(Object? value) => DateTime.tryParse(_text(value)) ?? DateTime.fromMillisecondsSinceEpoch(0);
List<Map<String, dynamic>> _list(Object? value) =>
    value is List ? value.whereType<Map<String, dynamic>>().toList() : const [];

class HealthCounts {
  const HealthCounts(this.counts);

  final Map<Health, int> counts;

  factory HealthCounts.fromJson(Map<String, dynamic>? json) => HealthCounts({
        for (final health in Health.values) health: _int(json?[health.wire]),
      });

  int operator [](Health health) => counts[health] ?? 0;

  int get total => counts.values.fold(0, (sum, count) => sum + count);
}

class DashboardSummary {
  const DashboardSummary({
    required this.scope,
    required this.periodId,
    required this.periodName,
    required this.startDate,
    required this.endDate,
    required this.elapsedPercent,
    required this.objectiveCount,
    required this.keyResultCount,
    required this.averageProgress,
    required this.expectedProgress,
    required this.health,
    required this.dueSoonCount,
  });

  final DashboardScope scope;
  final int periodId;
  final String periodName;
  final DateTime startDate;
  final DateTime endDate;
  final int elapsedPercent;
  final int objectiveCount;
  final int keyResultCount;
  final int averageProgress;
  final int expectedProgress;
  final HealthCounts health;
  final int dueSoonCount;

  int get behindCount => health[Health.atRisk] + health[Health.offTrack];

  factory DashboardSummary.fromJson(Map<String, dynamic> json) => DashboardSummary(
        scope: DashboardScope.fromWire(json['scope'] as String?),
        periodId: _int(json['periodId']),
        periodName: _text(json['periodName']),
        startDate: _date(json['startDate']),
        endDate: _date(json['endDate']),
        elapsedPercent: _int(json['elapsedPercent']),
        objectiveCount: _int(json['objectiveCount']),
        keyResultCount: _int(json['keyResultCount']),
        averageProgress: _int(json['averageProgress']),
        expectedProgress: _int(json['expectedProgress']),
        health: HealthCounts.fromJson(json['health'] as Map<String, dynamic>?),
        dueSoonCount: _int(json['dueSoonCount']),
      );
}

class TrendPoint {
  const TrendPoint({required this.date, required this.expected, this.actual});

  final DateTime date;
  final int expected;

  /// Null for dates still ahead.
  final int? actual;

  factory TrendPoint.fromJson(Map<String, dynamic> json) => TrendPoint(
        date: _date(json['date']),
        expected: _int(json['expected']),
        actual: _intOrNull(json['actual']),
      );
}

class AttentionItem {
  const AttentionItem({
    required this.keyResultId,
    required this.title,
    required this.objectiveTitle,
    required this.ownerName,
    required this.progress,
    required this.expected,
    required this.gap,
    required this.health,
    required this.targetDate,
    required this.daysLeft,
  });

  final int keyResultId;
  final String title;
  final String objectiveTitle;
  final String ownerName;
  final int progress;
  final int expected;
  final int gap;
  final Health health;
  final DateTime targetDate;
  final int daysLeft;

  factory AttentionItem.fromJson(Map<String, dynamic> json) => AttentionItem(
        keyResultId: _int(json['keyResultId']),
        title: _text(json['title']),
        objectiveTitle: _text(json['objectiveTitle']),
        ownerName: _text(json['ownerName']),
        progress: _int(json['progress']),
        expected: _int(json['expected']),
        gap: _int(json['gap']),
        health: Health.fromWire(json['health'] as String?),
        targetDate: _date(json['targetDate']),
        daysLeft: _int(json['daysLeft']),
      );
}

class DashboardAttention {
  const DashboardAttention({required this.behind, required this.dueSoon});

  final List<AttentionItem> behind;
  final List<AttentionItem> dueSoon;

  factory DashboardAttention.fromJson(Map<String, dynamic> json) => DashboardAttention(
        behind: _list(json['behind']).map(AttentionItem.fromJson).toList(),
        dueSoon: _list(json['dueSoon']).map(AttentionItem.fromJson).toList(),
      );
}

/// What a breakdown splits its scope by.
enum BreakdownBy {
  department('department'),
  user('user');

  const BreakdownBy(this.wire);
  final String wire;
}

/// One row of a breakdown: a department, or a person.
class BreakdownRow {
  const BreakdownRow({
    required this.id,
    required this.name,
    required this.objectiveCount,
    required this.averageProgress,
    required this.health,
    this.departmentName,
    this.userCount,
  });

  /// Null for the row that collects objectives with no department.
  final int? id;
  final String name;

  /// For a person, the department they sit in.
  final String? departmentName;

  /// For a department, its headcount.
  final int? userCount;

  final int objectiveCount;
  final int averageProgress;
  final HealthCounts health;

  int get behindCount => health[Health.atRisk] + health[Health.offTrack];

  factory BreakdownRow.fromJson(Map<String, dynamic> json) => BreakdownRow(
        id: _intOrNull(json['id']),
        name: _text(json['name']),
        departmentName: json['departmentName'] as String?,
        userCount: _intOrNull(json['userCount']),
        objectiveCount: _int(json['objectiveCount']),
        averageProgress: _int(json['averageProgress']),
        health: HealthCounts.fromJson(json['health'] as Map<String, dynamic>?),
      );

  static List<BreakdownRow> listFromJson(Map<String, dynamic> json) =>
      _list(json['rows']).map(BreakdownRow.fromJson).toList();
}

/// Everything one dashboard screen shows, fetched together.
class DashboardData {
  const DashboardData({
    required this.summary,
    required this.trend,
    required this.attention,
    this.breakdownBy,
    this.breakdown = const [],
  });

  final DashboardSummary summary;
  final List<TrendPoint> trend;
  final DashboardAttention attention;

  /// Null for the personal view, which has nothing to split.
  final BreakdownBy? breakdownBy;
  final List<BreakdownRow> breakdown;

  static List<TrendPoint> trendFromJson(Map<String, dynamic> json) =>
      _list(json['points']).map(TrendPoint.fromJson).toList();
}
