import { useI18n } from '../../context/useI18n';
import HealthBadge from './HealthBadge';
import { formatDate } from './chartTheme';
import './Insights.css';

const dueText = (daysLeft, t) => {
    if (daysLeft < 0) return t('insights.attention.overdue', { count: Math.abs(daysLeft) });
    if (daysLeft === 0) return t('insights.attention.dueToday');
    return t('insights.attention.daysLeft', { count: daysLeft });
};

/** Key results that need a look: behind the calendar, or due. */
const AttentionList = ({ items = [], emptyText }) => {
    const { t, language } = useI18n();

    if (items.length === 0) {
        return <p className="insights-empty">{emptyText ?? t('insights.attention.none')}</p>;
    }

    return (
        <ul className="attention-list">
            {items.map((item) => (
                <li key={item.keyResultId} className="attention-item">
                    <div className="attention-main">
                        <span className="attention-title">{item.title}</span>
                        <span className="attention-meta">
                            {item.objectiveTitle} · {t('insights.attention.owner', { name: item.ownerName })}
                        </span>
                    </div>
                    <div className="attention-figures">
                        <HealthBadge health={item.health} compact />
                        <span className="attention-progress">
                            {t('insights.attention.progressOf', { progress: item.progress, expected: item.expected })}
                        </span>
                        <span className={`attention-due${item.daysLeft < 0 ? ' is-overdue' : ''}`}
                            title={formatDate(item.targetDate, language, { day: 'numeric', month: 'long', year: 'numeric' })}>
                            {dueText(item.daysLeft, t)}
                        </span>
                    </div>
                </li>
            ))}
        </ul>
    );
};

export default AttentionList;
