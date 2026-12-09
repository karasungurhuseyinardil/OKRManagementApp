/**
 * Main Application Component
 *
 * Sets up routing, the chosen language and authentication context for the OKR
 * Management application.
 */

import { BrowserRouter as Router, Routes, Route, Navigate } from 'react-router-dom';
import { I18nProvider } from './context/I18nProvider';
import { AuthProvider } from './context/AuthProvider';
import { PeriodProvider } from './context/PeriodProvider';
import { FeedbackProvider } from './context/FeedbackProvider';
import ProtectedRoute from './components/Auth/ProtectedRoute';
import MainLayout from './components/Layout/MainLayout';

// Pages
import Login from './pages/Login/Login';
import Dashboard from './pages/Dashboard/Dashboard';
import CompanyOKRs from './pages/CompanyOKRs/CompanyOKRs';
import TeamOKRs from './pages/TeamOKRs/TeamOKRs';
import UserOKRs from './pages/UserOKRs/UserOKRs';
import PendingOKRs from './pages/PendingOKRs/PendingOKRs';
import Profile from './pages/Profile/Profile';
import Reports from './pages/Reports/Reports';
import AdminPanel from './pages/AdminPanel/AdminPanel';
import OrganizationTree from './pages/OrganizationTree/OrganizationTree';
import ForgotPassword from './pages/PasswordReset/ForgotPassword';
import ResetPassword from './pages/PasswordReset/ResetPassword';

// Styles
import './index.css';

function App() {
  return (
    // The language wraps everything: the login page speaks it too.
    <I18nProvider>
      <AuthProvider>
        <Router>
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
        </Router>
      </AuthProvider>
    </I18nProvider>
  );
}

export default App;
