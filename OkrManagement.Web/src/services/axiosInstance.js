/**
 * Axios Instance Configuration
 * 
 * This file creates a pre-configured axios instance with:
 * - Base URL configuration
 * - Request interceptor for JWT token injection
 * - Response interceptor for error handling
 * - Automatic token refresh logic (if needed)
 */

import axios from 'axios';
import { API_BASE_URL, TOKEN_KEY } from '../config/api';
import { readStoredLanguage } from '../i18n/language';
import { authService } from './authService';
import { COMPANY_HEADER, readSelectedCompanyId } from '../config/companyScope';

// Shared across requests so concurrent 401s trigger one refresh, not several.
let refreshPromise = null;

// Create axios instance with default configuration
const axiosInstance = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    'Content-Type': 'application/json',
  },
  timeout: 30000, // 30 seconds timeout
});

/**
 * Request Interceptor
 * 
 * Automatically attaches JWT token to all outgoing requests
 * Best practice: Get token from storage for each request
 */
axiosInstance.interceptors.request.use(
  (config) => {
    const token = authService.getToken();
    
    if (token) {
      // Attach token to Authorization header
      // Format: Bearer <token>
      config.headers.Authorization = `Bearer ${token}`;
    }

    // Read per request, not once at module load: the language can change while
    // the app is open, and the API words its messages from this header.
    config.headers['Accept-Language'] = readStoredLanguage();

    // Only an administrator's pick is honoured; the API ignores it for anyone else.
    const companyId = readSelectedCompanyId();
    if (companyId) {
      config.headers[COMPANY_HEADER] = String(companyId);
    }

    return config;
  },
  (error) => {
    return Promise.reject(error);
  }
);

/**
 * Response Interceptor
 * 
 * Handles common response scenarios:
 * - 401 Unauthorized: Token expired or invalid
 * - 403 Forbidden: User lacks permission
 * - Network errors: Handle gracefully
 */
axiosInstance.interceptors.response.use(
  (response) => {
    // Successful response - return data directly
    return response;
  },
  async (error) => {
    const original = error.config;

    // Handle 401 Unauthorized: the access token is short-lived, so the usual
    // cause is expiry rather than a real authorization failure. Try the refresh
    // token once, then give up and send the user to the login page.
    if (error.response?.status === 401 && original && !original._retried) {
      original._retried = true;

      // While one refresh is in flight, every other 401 waits for it instead of
      // starting its own: the API rotates the token, so a second refresh with
      // the same one would look like a stolen token and kill the session. The
      // token that was refused goes along, so another tab's newer one is used.
      const rejectedToken = original.headers?.Authorization?.replace('Bearer ', '') ?? null;
      refreshPromise ??= authService.refreshSession(rejectedToken).finally(() => {
        refreshPromise = null;
      });

      const token = await refreshPromise;

      if (token) {
        original.headers.Authorization = `Bearer ${token}`;
        return axiosInstance(original);
      }

      authService.logout();
      window.location.href = '/login';

      return Promise.reject(error);
    }

    if (error.response?.status === 401) {
      authService.logout();
      window.location.href = '/login';

      return Promise.reject(error);
    }
    
    // Handle 403 Forbidden
    if (error.response?.status === 403) {
      console.error('Access denied. You do not have permission to perform this action.');
    }
    
    // Handle network errors
    if (!error.response) {
      console.error('Network error. Please check your connection.');
    }
    
    return Promise.reject(error);
  }
);

export default axiosInstance;
