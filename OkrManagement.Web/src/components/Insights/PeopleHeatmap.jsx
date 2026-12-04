import { useI18n } from '../../context/useI18n';
import { HEALTH_STYLES, PROGRESS_SCALE, formatPercent, progressFill } from './chartTheme';
import './Insights.css';

/**
 * Every person in the scope with a cell per objective, shaded by progress.
 * People hold different objectives, so this is a row of cells per person
 * rather than a fixed grid. The health of each cell is its icon, so a lagging
 * objective stands out without a second colour scale.
 */
const PeopleHeatmap = ({ rows = [] }) => {
    const { t, language } = useI18n();

    if (rows.length === 0) {
        return <p className="insights-empty">{t('insights.breakdown.none')}</p>;
    }

    return (
        <div className="people-heatmap">
            <ul className="heatmap-scale" aria-label={t('insights.breakdown.scale')}>
                <li className="heatmap-scale-label">{t('insights.breakdown.scale')}</li>
                {PROGRESS_SCALE.map((bin) => (
                    <li key={bin.from}>
                        <span className="heatmap-scale-swatch" style={{ background: bin.fill }} />
                        {formatPercent(`${bin.from}-${bin.to}`, language)}
                    </li>
                ))}
            </ul>

            <ul className="heatmap-rows">
                {rows.map((row) => (
                    <li key={row.id} className="heatmap-row">
                        <div className="heatmap-person">
                            <span className="heatmap-name">{row.name}</span>
                            <span className="heatmap-department">
                                {row.departmentName ?? t('insights.breakdown.noDepartment')}
                            </span>
                        </div>
                        <span className="heatmap-average" title={t('insights.breakdown.averageProgress')}>
                            {row.objectiveCount > 0 ? formatPercent(row.averageProgress, language) : '-'}
                        </span>
                        <div className="heatmap-cells">
                            {row.objectives.length === 0 && (
                                <span className="heatmap-none">{t('insights.breakdown.noObjectives')}</span>
                            )}
                            {row.objectives.map((objective) => {
                                const bin = progressFill(objective.progress);
                                const Icon = HEALTH_STYLES[objective.health]?.icon;
                                const label = `${objective.title}: ${formatPercent(objective.progress, language)} · ${t(`insights.health.${objective.health}`)}`;

                                return (
                                    <span
                                        key={objective.id}
                                        className={`heatmap-cell health-${objective.health}`}
                                        style={{ background: bin.fill, color: bin.ink }}
                                        title={label}
                                        aria-label={label}
                                        tabIndex={0}
                                    >
                                        {Icon && ['atRisk', 'offTrack', 'cancelled'].includes(objective.health) && (
                                            <Icon size={11} aria-hidden="true" />
                                        )}
                                        {objective.progress}
                                    </span>
                                );
                            })}
                        </div>
                    </li>
                ))}
            </ul>
        </div>
    );
};

export default PeopleHeatmap;
