import { useI18n } from '../../context/useI18n';
import { HEALTH_STYLES } from './chartTheme';
import './Insights.css';

/** A health status as icon + word, coloured; never the colour alone. */
const HealthBadge = ({ health, compact = false }) => {
    const { t } = useI18n();
    const style = HEALTH_STYLES[health] ?? HEALTH_STYLES.onTrack;
    const Icon = style.icon;

    return (
        <span className={`health-badge${compact ? ' compact' : ''}`} style={{ '--health-color': style.color }}>
            <Icon size={14} aria-hidden="true" />
            <span>{t(`insights.health.${health}`)}</span>
        </span>
    );
};

export default HealthBadge;
