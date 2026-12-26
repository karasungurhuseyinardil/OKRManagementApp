/**
 * Authentication Context
 * 
 * Provides global authentication state and methods to all components.
 * Implements the React Context pattern for state management.
 */

import { useState, useEffect, useCallback } from 'react';
import { authService } from '../services/authService';
import { AuthContext } from './authContext';

/**
 * Authentication Provider Component
 * 
 * Wraps the application and provides authentication state and methods
 */
export const AuthProvider = ({ children }) => {
    const [user, setUser] = useState(null);
    const [isAuthenticated, setIsAuthenticated] = useState(false);
    const [isLoading, setIsLoading] = useState(true);

    // True once someone signs out on purpose. The page they were on is theirs,
    // not a place to send whoever signs in next.
    const [signedOut, setSignedOut] = useState(false);

    /**
     * Check authentication status on mount and page refresh
     */
    useEffect(() => {
        const checkAuth = () => {
            try {
                if (authService.isAuthenticated()) {
                    const userData = authService.getUserData();
                    setUser(userData);
                    setIsAuthenticated(true);
                } else {
                    setUser(null);
                    setIsAuthenticated(false);
                }
            } catch (error) {
                console.error('Error checking authentication:', error);
                setUser(null);
                setIsAuthenticated(false);
            } finally {
                setIsLoading(false);
            }
        };

        checkAuth();
    }, []);

    /**
     * Login handler
     * @param {string} email - User email
     * @param {string} password - User password
     * @returns {Promise<{success: boolean, message: string}>}
     */
    const signIn = useCallback(async (request) => {
        const result = await request;

        if (result.success) {
            const userData = authService.getUserData();
            setUser(userData);
            setIsAuthenticated(true);
            setSignedOut(false);
        }

        return result;
    }, []);

    const login = useCallback(
        (email, password) => signIn(authService.login(email, password)), [signIn]);

    const demoLogin = useCallback((account) => signIn(authService.demoLogin(account)), [signIn]);

    /**
     * Logout handler
     */
    const logout = useCallback(() => {
        // Fire and forget: the local session ends either way, and waiting on the
        // network to sign out would only make the UI feel stuck.
        authService.logoutRemote();
        setSignedOut(true);
        setUser(null);
        setIsAuthenticated(false);
    }, []);

    /**
     * Get user ID
     * @returns {string|null}
     */
    const getUserId = useCallback(() => {
        return authService.getUserId();
    }, []);

    /**
     * Get user roles
     * @returns {string[]}
     */
    const getUserRoles = useCallback(() => {
        return authService.getUserRoles();
    }, []);

    /**
     * Check if user has a specific role
     * @param {string} role - Role to check
     * @returns {boolean}
     */
    const hasRole = useCallback((role) => {
        return authService.hasRole(role);
    }, []);

    /**
     * Check if user has a specific permission
     * @param {string} permission - Permission to check
     * @returns {boolean}
     */
    const hasPermission = useCallback((permission) => {
        return authService.hasPermission(permission);
    }, []);

    /**
     * The account is on a temporary password and can do nothing until it is
     * replaced. Read from the stored token on each call, so it survives a page
     * reload and needs no state of its own.
     */
    const mustChangePassword = useCallback(() => {
        return authService.mustChangePassword();
    }, []);

    const isDepartmentManager = useCallback(() => {
        return authService.isDepartmentManager();
    }, []);

    /**
     * Get user email
     * @returns {string|null}
     */
    const getUserEmail = useCallback(() => {
        return authService.getUserEmail();
    }, []);

    /**
     * Get user name
     * @returns {string|null}
     */
    const getUserName = useCallback(() => {
        return authService.getUserName();
    }, []);

    // Context value
    const value = {
        user,
        isAuthenticated,
        isLoading,
        signedOut,
        login,
        demoLogin,
        logout,
        getUserId,
        getUserRoles,
        hasRole,
        hasPermission,
        mustChangePassword,
        isDepartmentManager,
        getUserEmail,
        getUserName
    };

    return (
        <AuthContext.Provider value={value}>
            {children}
        </AuthContext.Provider>
    );
};
