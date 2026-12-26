/**
 * Authentication Service
 * 
 * Handles all authentication-related operations:
 * - Login/Logout
 * - Token storage and retrieval
 * - Token validation
 * - User session management
 * 
 * Supports MOCK_MODE for testing without API
 */

import { storeSelectedCompanyId } from '../config/companyScope';
import axios from 'axios';
import { jwtDecode } from 'jwt-decode';
import { readStoredLanguage } from '../i18n/language';
import {
  API_BASE_URL,
  TOKEN_KEY,
  REFRESH_TOKEN_KEY,
  USER_KEY,
  MOCK_MODE,
  DEMO_USERS
} from '../config/api';

/**
 * Its own axios instance, deliberately without the shared interceptors: these
 * calls are the ones that mint and spend tokens, so they must not trigger a
 * refresh. It still says which language it wants the answers in, because the
 * API words its messages from that header.
 */
const authHttp = axios.create({ baseURL: API_BASE_URL });

authHttp.interceptors.request.use((config) => {
  config.headers['Accept-Language'] = readStoredLanguage();
  return config;
});

class AuthService {
  /**
   * Login user with email and password
   * @param {string} email - User's email
   * @param {string} password - User's password
   * @returns {Promise<{success: boolean, message: string, data?: any}>}
   */
  async login(email, password) {
    // ==========================================
    // MOCK MODE - For testing without API
    // ==========================================
    if (MOCK_MODE) {
      return this.mockLogin(email, password);
    }

    // ==========================================
    // REAL API MODE
    // ==========================================
    return this.signInWith(() => authHttp.post('/Auth/login', { email, password }));
  }

  /**
   * Whether this server lets visitors into its demo accounts. Any trouble
   * finding out counts as no: the ordinary form is there either way.
   */
  async isDemoAvailable() {
    if (MOCK_MODE) return false;

    try {
      const response = await authHttp.get('/Auth/demo');
      return response.data?.available === true;
    } catch {
      return false;
    }
  }

  /** Signs in to a demo account: 'manager' or 'member'. */
  async demoLogin(account) {
    return this.signInWith(() => authHttp.post('/Auth/demo-login', { account }));
  }

  /** Sends a sign-in request and keeps the session it answers with. */
  async signInWith(send) {
    try {
      const response = await send();

      const { token, refreshToken, message } = response.data;

      if (token) {
        this.setToken(token);
        this.setRefreshToken(refreshToken);
        const decodedToken = this.decodeToken(token);
        
        if (decodedToken) {
          this.setUserData(decodedToken);
        }
        
        return {
          success: true,
          message: message ?? null,
          data: decodedToken
        };
      }

      // No sentence of our own: the caller says it in the chosen language.
      return { success: false, message: null };
    } catch (error) {
      return {
        success: false,
        message: error.response?.data?.message ?? null
      };
    }
  }

  /**
   * Mock login for testing without API
   */
  mockLogin(email, password) {
    // Mock mode has no real accounts: any non-empty password signs in a demo user.
    const user = password
      ? DEMO_USERS.find(u => u.email.toLowerCase() === email.toLowerCase())
      : undefined;

    if (user) {
      // Create a mock JWT-like user data
      const mockUserData = {
        sub: user.id.toString(),
        'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier': user.id.toString(),
        'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress': user.email,
        'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name': `${user.firstName} ${user.lastName}`,
        'http://schemas.microsoft.com/ws/2008/06/identity/claims/role': user.roles,
        firstName: user.firstName,
        lastName: user.lastName,
        departmentName: user.departmentName,
        managerId: user.managerId,
        exp: Math.floor(Date.now() / 1000) + (7 * 24 * 60 * 60) // 7 days
      };

      // Create a fake token (just for storage purposes in mock mode)
      const mockToken = btoa(JSON.stringify(mockUserData));
      
      this.setToken(mockToken);
      this.setUserData(mockUserData);

      return {
        success: true,
        message: 'Login successful. (MOCK MODE)',
        data: mockUserData
      };
    }

    return {
      success: false,
      message: 'Invalid email or password.'
    };
  }

  /**
   * Change the signed-in user's password.
   *
   * Succeeding revokes every token issued to this user, including the one the
   * request was made with, so the caller has to sign in again afterwards.
   *
   * @param {string} currentPassword
   * @param {string} newPassword
   * @returns {Promise<{success: boolean, message: string}>}
   */
  async changePassword(currentPassword, newPassword) {
    if (MOCK_MODE) {
      return { success: true, message: null };
    }

    try {
      const response = await authHttp.post(
        '/Auth/change-password',
        { currentPassword, newPassword },
        { headers: { Authorization: `Bearer ${this.getToken()}` } }
      );

      return {
        success: true,
        message: response.data?.message ?? null
      };
    } catch (error) {
      const data = error.response?.data;
      // FluentValidation returns a ProblemDetails with an errors dictionary.
      const validationMessage = data?.errors
        ? Object.values(data.errors).flat().join(' ')
        : null;

      return {
        success: false,
        message: validationMessage || data?.message || null
      };
    }
  }

  /**
   * Asks for a reset link by e-mail. The API answers the same whether or not
   * the address is registered.
   * @param {string} email
   * @returns {Promise<{success: boolean, message: string|null}>}
   */
  async requestPasswordReset(email) {
    return this.postAnonymous('/Auth/forgot-password', { email });
  }

  /**
   * Sets a new password with the token from the e-mailed link.
   * @param {string} token
   * @param {string} newPassword
   * @returns {Promise<{success: boolean, message: string|null}>}
   */
  async resetPassword(token, newPassword) {
    return this.postAnonymous('/Auth/reset-password', { token, newPassword });
  }

  async postAnonymous(path, body) {
    try {
      const response = await authHttp.post(path, body);
      return { success: true, message: response.data?.message ?? null };
    } catch (error) {
      const data = error.response?.data;
      const validationMessage = data?.errors
        ? Object.values(data.errors).flat().join(' ')
        : null;

      return { success: false, message: validationMessage || data?.message || null };
    }
  }

  /**
   * Logout user - clear all stored authentication data
   */
  logout() {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(REFRESH_TOKEN_KEY);
    localStorage.removeItem(USER_KEY);
    // The next person to sign in on this browser starts from their own view.
    storeSelectedCompanyId(null);
  }

  /**
   * Ends the session server-side as well, so the refresh token cannot mint new
   * access tokens after the browser has forgotten it.
   */
  async logoutRemote() {
    const refreshToken = this.getRefreshToken();

    if (refreshToken && !MOCK_MODE) {
      try {
        await authHttp.post('/Auth/logout', { refreshToken });
      } catch (error) {
        // A session that cannot be ended remotely is still ended locally.
        console.error('Error ending the session remotely:', error);
      }
    }

    this.logout();
  }

  setRefreshToken(token) {
    if (token) {
      localStorage.setItem(REFRESH_TOKEN_KEY, token);
    }
  }

  getRefreshToken() {
    return localStorage.getItem(REFRESH_TOKEN_KEY);
  }

  /**
   * Trades the stored refresh token for a new pair. The old one is spent by the
   * API, so the new pair has to replace it here.
   *
   * Every tab shares the stored pair, and the API ends all sessions when a spent
   * token comes back. So only one tab refreshes at a time, and one that waited
   * takes the token the other tab got.
   *
   * @param {string|null} rejectedToken - the access token the API refused
   * @returns {Promise<string|null>} the new access token, or null when the
   *   session cannot be renewed and the user has to sign in again.
   */
  async refreshSession(rejectedToken = this.getToken()) {
    const renew = async () => {
      const current = this.getToken();
      return current && current !== rejectedToken ? current : this.exchangeRefreshToken();
    };

    // Missing outside https and in old browsers; there it works as one tab did.
    return navigator.locks ? navigator.locks.request('okr-session-refresh', renew) : renew();
  }

  /** The exchange itself. Call refreshSession, which keeps tabs apart. */
  async exchangeRefreshToken() {
    const refreshToken = this.getRefreshToken();
    if (!refreshToken) {
      return null;
    }

    try {
      const response = await authHttp.post('/Auth/refresh', { refreshToken });
      const { token, refreshToken: rotated } = response.data;

      if (!token) {
        return null;
      }

      this.setToken(token);
      this.setRefreshToken(rotated);

      const decodedToken = this.decodeToken(token);
      if (decodedToken) {
        this.setUserData(decodedToken);
      }

      return token;
    } catch (error) {
      console.error('Error refreshing the session:', error);
      return null;
    }
  }

  /**
   * Store JWT token
   * @param {string} token - JWT token
   */
  setToken(token) {
    localStorage.setItem(TOKEN_KEY, token);
  }

  /**
   * Retrieve stored JWT token
   * @returns {string|null} - JWT token or null
   */
  getToken() {
    return localStorage.getItem(TOKEN_KEY);
  }

  /**
   * Store user data extracted from token
   * @param {object} userData - User data
   */
  setUserData(userData) {
    localStorage.setItem(USER_KEY, JSON.stringify(userData));
  }

  /**
   * Retrieve stored user data
   * @returns {object|null} - User data or null
   */
  getUserData() {
    const userData = localStorage.getItem(USER_KEY);
    return userData ? JSON.parse(userData) : null;
  }

  /**
   * Decode JWT token to extract payload
   * @param {string} token - JWT token
   * @returns {object|null} - Decoded token payload
   */
  decodeToken(token) {
    try {
      // In mock mode, token is base64 encoded JSON
      if (MOCK_MODE) {
        return JSON.parse(atob(token));
      }
      return jwtDecode(token);
    } catch (error) {
      console.error('Error decoding token:', error);
      return null;
    }
  }

  /**
   * Check if token is expired
   * @param {string} token - JWT token
   * @returns {boolean} - True if expired
   */
  isTokenExpired(token) {
    try {
      let decoded;
      if (MOCK_MODE) {
        decoded = JSON.parse(atob(token));
      } else {
        decoded = jwtDecode(token);
      }
      
      if (!decoded.exp) return true;
      
      const expirationBuffer = 5 * 60; // 5 minutes in seconds
      const currentTime = Date.now() / 1000;
      
      return decoded.exp < (currentTime + expirationBuffer);
    } catch {
      return true;
    }
  }

  /**
   * Check if user is authenticated
   * @returns {boolean} - True if authenticated
   */
  isAuthenticated() {
    const token = this.getToken();
    if (!token) return false;
    
    return !this.isTokenExpired(token);
  }

  /**
   * Get user roles from token
   * @returns {string[]} - Array of user roles
   */
  getUserRoles() {
    const userData = this.getUserData();
    if (!userData) return [];
    
    const roles = userData['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] ||
                  userData.role || 
                  userData.roles || 
                  [];
    
    // Roles can come as an array or a comma-separated string
    if (Array.isArray(roles)) {
      // Check every element in the array - might be comma-separated
      return roles.flatMap(role => 
        typeof role === 'string' ? role.split(',').map(r => r.trim()) : [role]
      );
    }
    
    // If it is a single string, split by comma
    if (typeof roles === 'string') {
      return roles.split(',').map(r => r.trim());
    }
    
    return [roles];
  }

  /**
   * Check if user has specific role
   * @param {string} role - Role to check
   * @returns {boolean} - True if user has role
   */
  hasRole(role) {
    const roles = this.getUserRoles();
    const roleList = Array.isArray(roles) ? roles : [roles];
    const roleToCheck = role.toLowerCase();
    return roleList.some(r => r && typeof r === 'string' && r.toLowerCase() === roleToCheck);
  }

  /**
   * Get user permissions from token
   * @returns {string[]} - Array of user permissions
   */
  getUserPermissions() {
    const userData = this.getUserData();
    if (!userData) return [];

    const permissions = userData.Permission || 
                        userData.permission || 
                        userData.permissions || 
                        [];

    if (Array.isArray(permissions)) {
        return permissions;
    }

    if (typeof permissions === 'string') {
        return permissions.split(',').map(p => p.trim());
    }

    return [permissions];
  }

  /**
   * Check if user has specific permission
   * @param {string} permission - Permission to check
   * @returns {boolean} - True if user has permission
   */
  /**
   * True while the account is on a password an administrator set. The API
   * refuses everything but changing it, so the UI sends the user there.
   */
  mustChangePassword() {
    const userData = this.getUserData();

    return userData?.must_change_password === 'true' || userData?.must_change_password === true;
  }

  /** Manages a department: opens that department's dashboard without Reports.View. */
  isDepartmentManager() {
    const userData = this.getUserData();

    return userData?.is_department_manager === 'true' || userData?.is_department_manager === true;
  }

  hasPermission(permission) {
    // Admin always has all permissions
    if (this.hasRole('Admin')) return true;

    const permissions = this.getUserPermissions();
    return permissions.includes(permission);
  }

  /**
   * Get user ID from token
   * @returns {string|null} - User ID or null
   */
  getUserId() {
    const userData = this.getUserData();
    if (!userData) return null;
    
    return userData['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'] ||
           userData.sub || 
           userData.userId || 
           userData.id ||
           null;
  }

  /**
   * Get user email from token
   * @returns {string|null} - User email or null
   */
  getUserEmail() {
    const userData = this.getUserData();
    if (!userData) return null;
    
    return userData['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress'] ||
           userData.email ||
           null;
  }

  /**
   * Get user name from token
   * @returns {string|null} - User name or null
   */
  getUserName() {
    const userData = this.getUserData();
    if (!userData) return null;
    
    return userData['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name'] ||
           userData.name ||
           userData.unique_name ||
           (userData.firstName && userData.lastName ? `${userData.firstName} ${userData.lastName}` : null) ||
           null;
  }
}

// Export singleton instance
export const authService = new AuthService();
