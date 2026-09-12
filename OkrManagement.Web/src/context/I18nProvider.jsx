/**
 * I18n Provider
 *
 * Holds the chosen language, remembers it in this browser, and hands out the
 * lookup that turns a key into what the app says. The first visit follows the
 * browser's own language when the app speaks it.
 */

import { useState, useCallback, useMemo, useEffect } from 'react';
import { I18nContext } from './i18nContext';
import { translations, DEFAULT_LANGUAGE } from '../i18n/translations';
import {
    LANGUAGE_STORAGE_KEY,
    isSupportedLanguage,
    readStoredLanguage
} from '../i18n/language';

/** Walks 'nav.myOkrs' through a dictionary; undefined when it is not there. */
const lookup = (dictionary, key) =>
    key.split('.').reduce((value, part) => (value == null ? undefined : value[part]), dictionary);

const fill = (text, params) =>
    Object.entries(params).reduce(
        (filled, [name, value]) => filled.replaceAll(`{${name}}`, String(value)),
        text
    );

export const I18nProvider = ({ children }) => {
    const [language, setLanguageState] = useState(readStoredLanguage);

    useEffect(() => {
        document.documentElement.lang = language;

        try {
            localStorage.setItem(LANGUAGE_STORAGE_KEY, language);
        } catch {
            // Storage blocked: the choice lasts for this visit only.
        }
    }, [language]);

    const setLanguage = useCallback((code) => {
        if (isSupportedLanguage(code)) {
            setLanguageState(code);
        }
    }, []);

    const t = useCallback((key, params) => {
        const text = lookup(translations[language], key)
            ?? lookup(translations[DEFAULT_LANGUAGE], key);

        if (text == null) {
            // Showing the key beats showing nothing: it says what is missing.
            return key;
        }

        return params ? fill(text, params) : text;
    }, [language]);

    const value = useMemo(() => ({ language, setLanguage, t }), [language, setLanguage, t]);

    return <I18nContext.Provider value={value}>{children}</I18nContext.Provider>;
};

export default I18nProvider;
