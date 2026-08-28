import { createContext } from 'react';

/**
 * Holds the OKR cycle the views are currently open on. In its own module so
 * PeriodProvider.jsx exports nothing but the provider, which is what React
 * Fast Refresh requires.
 */
export const PeriodContext = createContext(null);
