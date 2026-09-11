import { useContext } from 'react';
import { AuthContext } from './authContext';

/**
 * Access the authenticated session.
 *
 * @returns {{
 *   user: object|null,
 *   isAuthenticated: boolean,
 *   isLoading: boolean,
 *   signedOut: boolean,  // the session was ended on purpose, not found missing
 *   login: (email: string, password: string) => Promise<{success: boolean, message: string}>,
 *   logout: () => void,
 *   hasRole: (role: string) => boolean,
 *   hasPermission: (permission: string) => boolean,
 *   getUserId: () => number|null,
 *   getUserName: () => string
 * }}
 */
export const useAuth = () => {
    const context = useContext(AuthContext);

    if (!context) {
        throw new Error('useAuth must be used within an AuthProvider');
    }

    return context;
};
