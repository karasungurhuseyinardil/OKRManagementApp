/**
 * API Configuration
 * 
 * This file contains the base configuration for API communication.
 * Update the API_BASE_URL to match your API server's address.
 */

// ============================================================
// 🔧 MOCK MODE - Set to true to test without API connection
// ============================================================
export const MOCK_MODE = false;  // Set to false when API is running

// Base URL for the ASP.NET Core API
// Update this URL based on your API's running environment
export const API_BASE_URL = 'http://localhost:5180/api';

// Alternative URLs for different environments
export const ENVIRONMENTS = {
  development: 'http://localhost:5180/api',
  staging: 'https://staging-api.example.com/api',
  production: 'https://api.example.com/api'
};

// Token storage keys
export const TOKEN_KEY = 'okr_access_token';
export const REFRESH_TOKEN_KEY = 'okr_refresh_token';
export const USER_KEY = 'okr_user_data';

// Token expiration handling
export const TOKEN_EXPIRY_BUFFER = 5 * 60 * 1000; // 5 minutes in milliseconds

/**
 * Get the current environment's API URL
 * You can extend this to use environment variables
 */
export const getApiUrl = () => {
  const env = import.meta.env.MODE || 'development';
  return ENVIRONMENTS[env] || API_BASE_URL;
};

// ============================================================
// 🧪 DEMO USERS - For testing without LDAP
// ============================================================
export const DEMO_USERS = [
  {
    id: 1,
    email: 'admin@example.com',
    password: 'admin-seed-password',
    firstName: 'Admin',
    lastName: 'User',
    departmentName: 'IT Department',
    roles: ['Admin', 'Manager'],
    managerId: null
  },
  {
    id: 2,
    email: 'manager@example.com',
    password: 'manager-seed-password',
    firstName: 'John',
    lastName: 'Manager',
    departmentName: 'Engineering',
    roles: ['Manager'],
    managerId: 1
  },
  {
    id: 3,
    email: 'user@example.com',
    password: 'user-seed-password',
    firstName: 'Jane',
    lastName: 'Developer',
    departmentName: 'Engineering',
    roles: ['User'],
    managerId: 2
  },
  {
    id: 4,
    email: 'test@example.com',
    password: 'test-seed-password',
    firstName: 'Test',
    lastName: 'User',
    departmentName: 'QA',
    roles: ['User'],
    managerId: 2
  }
];

// Demo Company Objectives
export const DEMO_COMPANY_OBJECTIVES = [
  {
    id: 1,
    title: 'Increase Customer Satisfaction',
    weight: 30,
    progress: 75,
    statusId: 1,
    createdDate: '2026-01-01T00:00:00',
    totalWeight: 100,
    okrObjectives: [
      {
        id: 1,
        title: 'Reduce response time to under 2 hours',
        weight: 15,
        progress: 80,
        statusId: 1,
        createdDate: '2026-01-05T00:00:00',
        createdByUserName: 'John Manager',
        keyResults: [
          { id: 1, title: 'Implement ticketing system', targetDate: '2026-03-01', progress: 100 },
          { id: 2, title: 'Hire 2 support staff', targetDate: '2026-02-15', progress: 50 }
        ]
      }
    ]
  },
  {
    id: 2,
    title: 'Launch New Product Line',
    weight: 40,
    progress: 45,
    statusId: 2,
    createdDate: '2026-01-01T00:00:00',
    totalWeight: 100,
    okrObjectives: []
  },
  {
    id: 3,
    title: 'Improve Team Productivity',
    weight: 30,
    progress: 60,
    statusId: 1,
    createdDate: '2026-01-01T00:00:00',
    totalWeight: 100,
    okrObjectives: []
  }
];

// Demo User OKRs
export const DEMO_USER_OKRS = [
  {
    id: 101,
    title: 'Complete Frontend Development Training',
    weight: 25,
    progress: 65,
    statusId: 1,
    createdDate: '2026-01-15T00:00:00',
    updatedDate: '2026-02-01T00:00:00',
    createdByUserName: 'Jane Developer',
    totalWeight: 100,
    keyResults: [
      { id: 101, title: 'Complete React course', targetDate: '2026-02-28', progress: 80, createdDate: '2026-01-15' },
      { id: 102, title: 'Build 3 practice projects', targetDate: '2026-03-15', progress: 33, createdDate: '2026-01-15' }
    ]
  },
  {
    id: 102,
    title: 'Improve Code Review Process',
    weight: 25,
    progress: 40,
    statusId: 2,
    createdDate: '2026-01-20T00:00:00',
    updatedDate: '2026-02-05T00:00:00',
    createdByUserName: 'Jane Developer',
    totalWeight: 100,
    keyResults: [
      { id: 103, title: 'Review 10 PRs per week', targetDate: '2026-03-30', progress: 50, createdDate: '2026-01-20' },
      { id: 104, title: 'Create review guidelines doc', targetDate: '2026-02-20', progress: 25, createdDate: '2026-01-20' }
    ]
  }
];

// Demo Subordinates (for Team OKRs page)
export const DEMO_SUBORDINATES = [
  { id: 3, firstName: 'Jane', lastName: 'Developer', departmentName: 'Engineering' },
  { id: 4, firstName: 'Test', lastName: 'User', departmentName: 'QA' }
];
