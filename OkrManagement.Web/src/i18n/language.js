/**
 * Where the chosen language lives.
 *
 * The provider owns the choice, but the axios instance has to read it too - it
 * sends the language with every request so the API words its messages the same
 * way the interface does. Both read it from here rather than each spelling the
 * storage key themselves.
 */

import { LANGUAGES, DEFAULT_LANGUAGE } from './translations';

export const LANGUAGE_STORAGE_KEY = 'okr-language';

export const isSupportedLanguage = (code) =>
    LANGUAGES.some((language) => language.code === code);

/** The language to start from: the remembered one, the browser's, or the default. */
export const readStoredLanguage = () => {
    try {
        const stored = localStorage.getItem(LANGUAGE_STORAGE_KEY);
        if (stored && isSupportedLanguage(stored)) {
            return stored;
        }
    } catch {
        // Storage blocked: fall through to the browser's language.
    }

    const preferred = (navigator.language ?? '').slice(0, 2).toLowerCase();

    return isSupportedLanguage(preferred) ? preferred : DEFAULT_LANGUAGE;
};
