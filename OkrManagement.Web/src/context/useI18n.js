import { useContext } from 'react';
import { I18nContext } from './i18nContext';

/**
 * The chosen language and what the app says in it.
 *
 * @returns {{
 *   language: string,
 *   setLanguage: (code: string) => void,
 *   t: (key: string, params?: Record<string, string|number>) => string
 * }}
 */
export const useI18n = () => {
    const context = useContext(I18nContext);

    if (!context) {
        throw new Error('useI18n must be used within an I18nProvider');
    }

    return context;
};
