import {
    ResponsiveContainer,
    BarChart,
    Bar,
    XAxis,
    YAxis,
    CartesianGrid,
    Tooltip,
    LabelList,
    Cell
} from 'recharts';
import { useI18n } from '../../context/useI18n';
import { CHART_COLORS, HEALTH_ORDER, HEALTH_STYLES, formatPercent } from './chartTheme';
import './Insights.css';

const DepartmentTooltip = ({ active, payload, t, language }) => {
    if (!active || !payload?.length) {
        return null;
    }

    const row = payload[0].payload;

    return (
        <div className="chart-tooltip">
            <div className="chart-tooltip-title">{row.name}</div>
            <div className="chart-tooltip-row">
                <span>{t('insights.breakdown.averageProgress')}</span>
                <strong>{formatPercent(row.averageProgress, language)}</strong>
            </div>
            <div className="chart-tooltip-row">
                <span>{t('insights.breakdown.objectives', { count: row.objectiveCount })}</span>
            </div>
            {HEALTH_ORDER.filter((key) => row.health[key] > 0).map((key) => {
                const Icon = HEALTH_STYLES[key].icon;
                return (
                    <div key={key} className="chart-tooltip-row">
                        <Icon size={12} color={HEALTH_STYLES[key].color} aria-hidden="true" />
                        <span>{t(`insights.health.${key}`)}</span>
                        <strong>{row.health[key]}</strong>
                    </div>
                );
            })}
            <div className="chart-tooltip-hint">{t('insights.breakdown.clickHint')}</div>
        </div>
    );
};

/**
 * Departments ranked by average progress. One measure, so one colour; the
 * selected department stays full strength and the rest step back.
 */
const DepartmentBars = ({ rows = [], selectedId, onSelect }) => {
    const { t, language } = useI18n();

    if (rows.length === 0) {
        return <p className="insights-empty">{t('insights.breakdown.none')}</p>;
    }

    const data = [...rows]
        .sort((a, b) => b.averageProgress - a.averageProgress)
        .map((row) => ({ ...row, key: row.id ?? 'none' }));

    const height = Math.max(160, data.length * 40 + 32);
    const hasSelection = selectedId !== undefined;

    return (
        <div className="department-bars" style={{ height }}>
            <ResponsiveContainer width="100%" height="100%">
                <BarChart data={data} layout="vertical" margin={{ top: 0, right: 48, bottom: 0, left: 8 }}
                    barCategoryGap={10}>
                    <CartesianGrid stroke={CHART_COLORS.grid} horizontal={false} />
                    <XAxis type="number" domain={[0, 100]} ticks={[0, 25, 50, 75, 100]}
                        tickFormatter={(value) => formatPercent(value, language)}
                        stroke={CHART_COLORS.baseline}
                        tick={{ fill: CHART_COLORS.axis, fontSize: 12 }} tickLine={false} />
                    <YAxis type="category" dataKey="name" width={140}
                        stroke="transparent"
                        tick={{ fill: 'rgba(255, 255, 255, 0.8)', fontSize: 13 }} tickLine={false} />
                    <Tooltip content={<DepartmentTooltip t={t} language={language} />} cursor={{ fill: 'rgba(255, 255, 255, 0.04)' }} />
                    <Bar dataKey="averageProgress" radius={[0, 4, 4, 0]} maxBarSize={22}
                        cursor="pointer"
                        onClick={(entry) => onSelect?.(entry.payload?.id ?? entry.id ?? null)}
                        isAnimationActive={false}>
                        {data.map((row) => (
                            <Cell key={row.key} fill={CHART_COLORS.bar}
                                fillOpacity={hasSelection && (row.id ?? null) !== selectedId ? 0.35 : 1} />
                        ))}
                        <LabelList dataKey="averageProgress" position="right"
                            formatter={(value) => formatPercent(value, language)}
                            style={{ fill: 'rgba(255, 255, 255, 0.85)', fontSize: 12 }} />
                    </Bar>
                </BarChart>
            </ResponsiveContainer>
        </div>
    );
};

export default DepartmentBars;
