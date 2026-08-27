/**
 * Stats Card Component
 * 
 * Displays a statistic with an icon and optional trend indicator
 */

import './StatsCard.css';

const StatsCard = ({
    title,
    value,
    icon: Icon,
    trend,
    trendLabel,
    subtitle,
    color = 'primary'
}) => {
    return (
        <div className={`stats-card card stats-${color}`}>
            <div className="stats-card-content">
                <div className="stats-info">
                    <span className="stats-title">{title}</span>
                    <span className="stats-value">{value}</span>
                    {subtitle && (
                        <span className="stats-subtitle">{subtitle}</span>
                    )}
                    {trend !== undefined && (
                        <span className={`stats-trend ${trend >= 0 ? 'up' : 'down'}`}>
                            {trend >= 0 ? '↑' : '↓'} {Math.abs(trend)}%
                            {trendLabel && <span className="trend-label">{trendLabel}</span>}
                        </span>
                    )}
                </div>
                {Icon && (
                    <div className={`stats-icon stats-icon-${color}`}>
                        <Icon size={24} />
                    </div>
                )}
            </div>
        </div>
    );
};

export default StatsCard;
