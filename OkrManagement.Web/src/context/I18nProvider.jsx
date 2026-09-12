/**
 * I18n Provider
 *
 * Holds the chosen language, remembers it in this browser, and hands out the
 * lookup that turns a key into what the app says. The first visit follows the
 * browser's own language when the app speaks it.
 */

import { useState, useCallback, useMemo, useEffect } from 'react';
import { I18nContext } from './i18nContext';
import { translations, LANGUAGES, DEFAULT_LANGUAGE } from '../i18n/translations';

const STORAGE_KEY = 'okr-language';

const isSupported = (code) => LANGUAGES.some((language) => language.code === code);

const initialLanguage = () => {
    try {
        const stored = localStorage.getItem(STORAGE_KEY);
        if (stored && isSupported(stored)) {
            return stored;
        }
    } catch {
        // Storage blocked: fall through to the browser's language.
    }

    const preferred = (navigator.language ?? '').slice(0, 2).toLowerCase();

    return isSupported(preferred) ? preferred : DEFAULT_LANGUAGE;
};

/** Walks 'nav.myOkrs' through a dictionary; undefined when it is not there. */
const lookup = (dictionary, key) =>
    key.split('.').reduce((value, part) => (value == null ? undefined : value[part]), dictionary);

const fill = (text, params) =>
    Object.entries(params).reduce(
        (filled, [name, value]) => filled.replaceAll(`{${name}}`, String(value)),
        text
    );

export const I18nProvider = ({ children }) => {
    const [language, setLanguageState] = useState(initialLanguage);

    useEffect(() => {
        document.documentElement.lang = language;

        try {
            localStorage.setItem(STORAGE_KEY, language);
        } catch {
            // Storage blocked: the choice lasts for this visit only.
        }
    }, [language]);

    const setLanguage = useCallback((code) => {
        if (isSupported(code)) {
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
