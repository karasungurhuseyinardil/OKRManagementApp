import { useI18n } from '../../context/useI18n';
import './Insights.css';

/** Whose objectives the dashboard reads. Only scopes the caller may open are offered. */
const ScopeSwitch = ({ scopes, value, onChange }) => {
    const { t } = useI18n();

    if (scopes.length < 2) {
        return null;
    }

    return (
        <div className="scope-switch" role="radiogroup" aria-label={t('insights.scope.label')}>
            {scopes.map((scope) => (
                <button
                    key={scope}
                    type="button"
                    role="radio"
                    aria-checked={value === scope}
                    className={`scope-switch-option${value === scope ? ' is-active' : ''}`}
                    onClick={() => onChange(scope)}
                >
                    {t(`insights.scope.${scope}`)}
                </button>
            ))}
        </div>
    );
};

export default ScopeSwitch;
