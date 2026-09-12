/**
 * Language Picker
 *
 * Sits in the top bar next to the period. Two languages, so a plain pair of
 * buttons says more than a dropdown would.
 */

import { Languages } from 'lucide-react';
import { useI18n } from '../../context/useI18n';
import { LANGUAGES } from '../../i18n/translations';
import './LanguagePicker.css';

const LanguagePicker = () => {
    const { language, setLanguage, t } = useI18n();

    return (
        <div className="language-picker" title={t('language.change')}>
            <Languages size={16} className="language-picker-icon" />
            <span className="language-picker-label">{t('language.label')}</span>
            <div className="language-picker-options" role="group" aria-label={t('language.change')}>
                {LANGUAGES.map((option) => (
                    <button
                        key={option.code}
                        type="button"
                        className={`language-option ${language === option.code ? 'active' : ''}`}
                        onClick={() => setLanguage(option.code)}
                        aria-pressed={language === option.code}
                        title={option.label}
                    >
                        {option.short}
                    </button>
                ))}
            </div>
        </div>
    );
};

export default LanguagePicker;
