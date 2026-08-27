import { createContext } from 'react';

/**
 * Holds the authenticated session. Lives in its own module so that
 * AuthContext.jsx exports nothing but the provider component, which is what
 * React Fast Refresh requires.
 */
export const AuthContext = createContext(null);
