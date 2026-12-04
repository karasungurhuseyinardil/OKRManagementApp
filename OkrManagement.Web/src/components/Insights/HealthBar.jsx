import { useI18n } from '../../context/useI18n';
import { HEALTH_ORDER, HEALTH_STYLES, formatPercent } from './chartTheme';
import './Insights.css';

/**
 * Objectives by health, as one segmented bar with the counts listed beside it.
 * Part-to-whole with at most five parts: a bar reads better than a donut, and
 * the list carries the numbers so nobody has to measure segments.
 */
const HealthBar = ({ health }) => {
    const { t, language } = useI18n();
    const total = HEALTH_ORDER.reduce((sum, key) => sum + (health?.[key] ?? 0), 0);

    if (total === 0) {
        return <p className="insights-empty">{t('insights.health.empty')}</p>;
    }

    return (
        <div className="health-bar">
            <div className="health-bar-track" role="img"
                aria-label={HEALTH_ORDER
                    .map((key) => `${t(`insights.health.${key}`)}: ${health[key] ?? 0}`)
                    .join(', ')}>
                {HEALTH_ORDER.filter((key) => health[key] > 0).map((key) => (
                    <span
                        key={key}
                        className="health-bar-segment"
                        style={{ flexGrow: health[key], background: HEALTH_STYLES[key].color }}
                        title={`${t(`insights.health.${key}`)}: ${health[key]}`}
                    />
                ))}
            </div>

            <ul className="health-legend">
                {HEALTH_ORDER.map((key) => {
                    const Icon = HEALTH_STYLES[key].icon;
                    const count = health[key] ?? 0;

                    return (
                        <li key={key} className={count === 0 ? 'is-zero' : ''}>
                            <span className="health-legend-swatch" style={{ background: HEALTH_STYLES[key].color }} />
                            <Icon size={14} aria-hidden="true" />
                            <span className="health-legend-label">{t(`insights.health.${key}`)}</span>
                            <span className="health-legend-value">{count}</span>
                            <span className="health-legend-share">{formatPercent(Math.round((count / total) * 100), language)}</span>
                        </li>
                    );
                })}
            </ul>
            <p className="insights-hint">{t('insights.health.hint')}</p>
        </div>
    );
};

export default HealthBar;
