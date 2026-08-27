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
import { authService } from './authService';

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
    // Handle 401 Unauthorized
    if (error.response?.status === 401) {
      // Token is invalid or expired
      // Clear authentication and redirect to login
      authService.logout();
      
      // Redirect to login page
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
