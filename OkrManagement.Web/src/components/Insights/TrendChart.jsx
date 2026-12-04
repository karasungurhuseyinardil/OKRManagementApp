import {
    ResponsiveContainer,
    LineChart,
    Line,
    XAxis,
    YAxis,
    CartesianGrid,
    Tooltip
} from 'recharts';
import { useI18n } from '../../context/useI18n';
import { CHART_COLORS, formatDate, formatPercent } from './chartTheme';
import './Insights.css';

const TrendTooltip = ({ active, payload, label, t, language }) => {
    if (!active || !payload?.length) {
        return null;
    }

    const point = payload[0].payload;

    return (
        <div className="chart-tooltip">
            <div className="chart-tooltip-title">{formatDate(label, language, { day: 'numeric', month: 'long' })}</div>
            {point.actual != null && (
                <div className="chart-tooltip-row">
                    <span className="chart-swatch line" style={{ background: CHART_COLORS.actual }} />
                    <span>{t('insights.trend.actual')}</span>
                    <strong>{formatPercent(point.actual, language)}</strong>
                </div>
            )}
            <div className="chart-tooltip-row">
                <span className="chart-swatch line dashed" style={{ borderColor: CHART_COLORS.expected }} />
                <span>{t('insights.trend.expected')}</span>
                <strong>{formatPercent(point.expected, language)}</strong>
            </div>
        </div>
    );
};

/**
 * Burn-up: where the scope stood each week against where the calendar says it
 * should. One axis, 0-100. Actual stops at today; expected runs to the end.
 */
const TrendChart = ({ points = [] }) => {
    const { t, language } = useI18n();

    if (points.length === 0) {
        return <p className="insights-empty">{t('insights.trend.empty')}</p>;
    }

    return (
        <div className="trend-chart">
            <ul className="chart-legend">
                <li>
                    <span className="chart-swatch line" style={{ background: CHART_COLORS.actual }} />
                    {t('insights.trend.actual')}
                </li>
                <li>
                    <span className="chart-swatch line dashed" style={{ borderColor: CHART_COLORS.expected }} />
                    {t('insights.trend.expected')}
                </li>
            </ul>

            <div className="trend-chart-plot">
                <ResponsiveContainer width="100%" height="100%">
                    <LineChart data={points} margin={{ top: 8, right: 16, bottom: 0, left: -12 }}>
                        <CartesianGrid stroke={CHART_COLORS.grid} vertical={false} />
                        <XAxis
                            dataKey="date"
                            tickFormatter={(value) => formatDate(value, language)}
                            stroke={CHART_COLORS.baseline}
                            tick={{ fill: CHART_COLORS.axis, fontSize: 12 }}
                            tickLine={false}
                            minTickGap={24}
                        />
                        <YAxis
                            domain={[0, 100]}
                            ticks={[0, 25, 50, 75, 100]}
                            tickFormatter={(value) => formatPercent(value, language)}
                            stroke="transparent"
                            tick={{ fill: CHART_COLORS.axis, fontSize: 12 }}
                            tickLine={false}
                        />
                        <Tooltip
                            content={<TrendTooltip t={t} language={language} />}
                            cursor={{ stroke: CHART_COLORS.axis, strokeWidth: 1 }}
                        />
                        <Line
                            type="monotone"
                            dataKey="expected"
                            stroke={CHART_COLORS.expected}
                            strokeWidth={2}
                            strokeDasharray="6 4"
                            dot={false}
                            activeDot={false}
                            isAnimationActive={false}
                        />
                        <Line
                            type="monotone"
                            dataKey="actual"
                            stroke={CHART_COLORS.actual}
                            strokeWidth={2}
                            dot={false}
                            activeDot={{ r: 5, strokeWidth: 2, stroke: '#15152c' }}
                            connectNulls={false}
                            isAnimationActive={false}
                        />
                    </LineChart>
                </ResponsiveContainer>
            </div>

            <details className="chart-table">
                <summary>{t('insights.showTable')}</summary>
                <table>
                    <thead>
                        <tr>
                            <th>{t('insights.trend.date')}</th>
                            <th>{t('insights.trend.actual')}</th>
                            <th>{t('insights.trend.expected')}</th>
                        </tr>
                    </thead>
                    <tbody>
                        {points.map((point) => (
                            <tr key={point.date}>
                                <td>{formatDate(point.date, language, { day: 'numeric', month: 'short', year: 'numeric' })}</td>
                                <td>{point.actual == null ? '-' : formatPercent(point.actual, language)}</td>
                                <td>{formatPercent(point.expected, language)}</td>
                            </tr>
                        ))}
                    </tbody>
                </table>
            </details>
        </div>
    );
};

export default TrendChart;
