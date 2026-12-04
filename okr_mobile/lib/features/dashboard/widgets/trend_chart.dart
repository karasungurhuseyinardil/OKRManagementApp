import 'package:fl_chart/fl_chart.dart';
import 'package:flutter/material.dart';

import '../../../core/format.dart';
import '../../../core/theme.dart';
import '../../../l10n/app_localizations.dart';
import '../dashboard_models.dart';
import 'section_card.dart';

const _actualColor = Color(0xFF338CED);
const _expectedColor = Color(0xFF9C9C9C);
const _gridColor = Color(0x14FFFFFF);
const _axisColor = Color(0x80FFFFFF);

/// Burn-up: what was done against what the calendar asked for. One measured
/// series and a dashed reference line, on one 0-100 axis. Touch shows the
/// values; the table carries the same numbers for anyone who wants them.
class TrendChart extends StatefulWidget {
  const TrendChart({super.key, required this.points, required this.language});

  final List<TrendPoint> points;
  final String language;

  @override
  State<TrendChart> createState() => _TrendChartState();
}

class _TrendChartState extends State<TrendChart> {
  bool _showTable = false;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final points = widget.points;
    final language = widget.language;

    if (points.isEmpty) {
      return EmptyNote(l10n.trendEmpty);
    }

    final origin = points.first.date;
    double x(TrendPoint point) => point.date.difference(origin).inHours / 24;

    final expected = [for (final point in points) FlSpot(x(point), point.expected.toDouble())];
    final actual = [
      for (final point in points)
        if (point.actual != null) FlSpot(x(point), point.actual!.toDouble()),
    ];
    final maxX = expected.last.x <= 0 ? 1.0 : expected.last.x;

    String dateAt(double value) =>
        formatShortDate(origin.add(Duration(hours: (value * 24).round())), language);

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Row(
          children: [
            _LegendLine(color: _actualColor, label: l10n.trendActual),
            const SizedBox(width: 20),
            _LegendLine(color: _expectedColor, label: l10n.trendExpected, dashed: true),
          ],
        ),
        const SizedBox(height: 12),
        // Room on the right for the last date label, which centres on the edge.
        Container(
          height: 220,
          padding: const EdgeInsets.only(right: 18),
          child: LineChart(
            LineChartData(
              minX: 0,
              maxX: maxX,
              minY: 0,
              maxY: 100,
              clipData: const FlClipData.all(),
              gridData: FlGridData(
                drawVerticalLine: false,
                horizontalInterval: 25,
                getDrawingHorizontalLine: (_) => const FlLine(color: _gridColor, strokeWidth: 1),
              ),
              borderData: FlBorderData(show: false),
              titlesData: FlTitlesData(
                topTitles: const AxisTitles(),
                rightTitles: const AxisTitles(),
                leftTitles: AxisTitles(
                  sideTitles: SideTitles(
                    showTitles: true,
                    reservedSize: 40,
                    interval: 25,
                    getTitlesWidget: (value, meta) => SideTitleWidget(
                      meta: meta,
                      child: Text(formatPercent(value.round(), language),
                          style: const TextStyle(color: _axisColor, fontSize: 11)),
                    ),
                  ),
                ),
                bottomTitles: AxisTitles(
                  sideTitles: SideTitles(
                    showTitles: true,
                    reservedSize: 26,
                    interval: maxX / 3,
                    getTitlesWidget: (value, meta) => SideTitleWidget(
                      meta: meta,
                      child: Text(dateAt(value), style: const TextStyle(color: _axisColor, fontSize: 11)),
                    ),
                  ),
                ),
              ),
              lineTouchData: LineTouchData(
                touchTooltipData: LineTouchTooltipData(
                  getTooltipColor: (_) => AppColors.surfaceRaised,
                  tooltipBorder: const BorderSide(color: Color(0x1FFFFFFF)),
                  fitInsideHorizontally: true,
                  fitInsideVertically: true,
                  maxContentWidth: 180,
                  getTooltipItems: (spots) => [
                    for (var i = 0; i < spots.length; i++)
                      LineTooltipItem(
                        '${i == 0 ? '${dateAt(spots[i].x)}\n' : ''}'
                        '${spots[i].barIndex == 0 ? l10n.trendExpected : l10n.trendActual}: '
                        '${formatPercent(spots[i].y.round(), language)}',
                        const TextStyle(color: AppColors.textPrimary, fontSize: 12, height: 1.4),
                      ),
                  ],
                ),
              ),
              lineBarsData: [
                LineChartBarData(
                  spots: expected,
                  color: _expectedColor,
                  barWidth: 2,
                  dashArray: const [6, 4],
                  dotData: const FlDotData(show: false),
                ),
                LineChartBarData(
                  spots: actual,
                  color: _actualColor,
                  barWidth: 2,
                  isStrokeCapRound: true,
                  dotData: FlDotData(
                    checkToShowDot: (spot, bar) => spot == bar.spots.last,
                    getDotPainter: (spot, percent, bar, index) => FlDotCirclePainter(
                      radius: 4,
                      color: _actualColor,
                      strokeWidth: 2,
                      strokeColor: AppColors.surface,
                    ),
                  ),
                ),
              ],
            ),
          ),
        ),
        Align(
          alignment: Alignment.centerLeft,
          child: TextButton.icon(
            onPressed: () => setState(() => _showTable = !_showTable),
            icon: Icon(_showTable ? Icons.expand_less : Icons.table_rows_outlined, size: 18),
            label: Text(_showTable ? l10n.hideTable : l10n.showTable),
          ),
        ),
        if (_showTable) _TrendTable(points: points, language: language),
      ],
    );
  }
}

class _LegendLine extends StatelessWidget {
  const _LegendLine({required this.color, required this.label, this.dashed = false});

  final Color color;
  final String label;
  final bool dashed;

  @override
  Widget build(BuildContext context) {
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        SizedBox(
          width: 18,
          height: 2,
          child: dashed
              ? Row(
                  mainAxisAlignment: MainAxisAlignment.spaceBetween,
                  children: List.generate(3, (_) => Container(width: 4, height: 2, color: color)),
                )
              : ColoredBox(color: color),
        ),
        const SizedBox(width: 8),
        Text(label, style: const TextStyle(fontSize: 13, color: AppColors.textSecondary)),
      ],
    );
  }
}

class _TrendTable extends StatelessWidget {
  const _TrendTable({required this.points, required this.language});

  final List<TrendPoint> points;
  final String language;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    const header = TextStyle(fontSize: 12, color: AppColors.textTertiary, fontWeight: FontWeight.w600);
    const cell = TextStyle(fontSize: 13, color: AppColors.textSecondary, fontFeatures: [FontFeature.tabularFigures()]);

    return Table(
      columnWidths: const {0: FlexColumnWidth(1.4), 1: FlexColumnWidth(), 2: FlexColumnWidth()},
      border: const TableBorder(horizontalInside: BorderSide(color: AppColors.border)),
      children: [
        TableRow(children: [
          _pad(Text(l10n.trendDate, style: header)),
          _pad(Text(l10n.trendActual, style: header)),
          _pad(Text(l10n.trendExpected, style: header)),
        ]),
        for (final point in points)
          TableRow(children: [
            _pad(Text(formatShortDate(point.date, language), style: cell)),
            _pad(Text(point.actual == null ? '-' : formatPercent(point.actual!, language), style: cell)),
            _pad(Text(formatPercent(point.expected, language), style: cell)),
          ]),
      ],
    );
  }

  static Widget _pad(Widget child) => Padding(padding: const EdgeInsets.symmetric(vertical: 6), child: child);
}
