/**
 * Main Application Component
 *
 * Sets up routing, the chosen language and authentication context for the OKR
 * Management application.
 */

import { lazy, Suspense } from 'react';
import { BrowserRouter as Router, Routes, Route, Navigate } from 'react-router-dom';
import { I18nProvider } from './context/I18nProvider';
import { AuthProvider } from './context/AuthProvider';
import { PeriodProvider } from './context/PeriodProvider';
import { FeedbackProvider } from './context/FeedbackProvider';
import ProtectedRoute from './components/Auth/ProtectedRoute';
import ErrorBoundary from './components/Feedback/ErrorBoundary';
import MainLayout from './components/Layout/MainLayout';

// Pages
import Login from './pages/Login/Login';

// Styles
import './index.css';

// Each page is its own file, fetched when first opened: signing in does not wait
// for the charts and the admin panel.
const Dashboard = lazy(() => import('./pages/Dashboard/Dashboard'));
const CompanyOKRs = lazy(() => import('./pages/CompanyOKRs/CompanyOKRs'));
const TeamOKRs = lazy(() => import('./pages/TeamOKRs/TeamOKRs'));
const UserOKRs = lazy(() => import('./pages/UserOKRs/UserOKRs'));
const PendingOKRs = lazy(() => import('./pages/PendingOKRs/PendingOKRs'));
const Profile = lazy(() => import('./pages/Profile/Profile'));
const Reports = lazy(() => import('./pages/Reports/Reports'));
const AdminPanel = lazy(() => import('./pages/AdminPanel/AdminPanel'));
const OrganizationTree = lazy(() => import('./pages/OrganizationTree/OrganizationTree'));
const ForgotPassword = lazy(() => import('./pages/PasswordReset/ForgotPassword'));
const ResetPassword = lazy(() => import('./pages/PasswordReset/ResetPassword'));

function App() {
  return (
    // The language wraps everything: the login page speaks it too.
    <I18nProvider>
      <ErrorBoundary>
        <AuthProvider>
          <Router>
            <Suspense fallback={null}>
              <Routes>
                {/* Public Routes */}
                <Route path="/login" element={<Login />} />
                <Route path="/forgot-password" element={<ForgotPassword />} />
                <Route path="/reset-password" element={<ResetPassword />} />

                {/* Protected Routes with Layout */}
                <Route
                  element={
                    <ProtectedRoute>
                      {/* Feedback sits outside the period, so loading the periods
                          can report its own failure like anything else. */}
                      <FeedbackProvider>
                        <PeriodProvider>
                          <MainLayout />
                        </PeriodProvider>
                      </FeedbackProvider>
                    </ProtectedRoute>
                  }
                >
                  <Route path="/dashboard" element={<Dashboard />} />
                  <Route path="/company-okrs" element={<CompanyOKRs />} />
                  <Route path="/team-okrs" element={<TeamOKRs />} />
                  <Route path="/organization-tree" element={<OrganizationTree />} />
                  <Route path="/my-okrs" element={<UserOKRs />} />
                  <Route path="/pending-okrs" element={<PendingOKRs />} />
                  <Route path="/profile" element={<Profile />} />
                  <Route path="/reports" element={<Reports />} />
                  <Route path="/admin" element={<AdminPanel />} />
                </Route>

                {/* Redirect root to dashboard */}
                <Route path="/" element={<Navigate to="/dashboard" replace />} />

                {/* Catch all - redirect to dashboard */}
                <Route path="*" element={<Navigate to="/dashboard" replace />} />
              </Routes>
            </Suspense>
          </Router>
        </AuthProvider>
      </ErrorBoundary>
    </I18nProvider>
  );
}

export default App;
