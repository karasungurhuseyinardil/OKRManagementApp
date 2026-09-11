/**
 * Protected Route Component
 * 
 * Wraps routes that require authentication.
 * Redirects to login page if user is not authenticated.
 */

import { Navigate, useLocation } from 'react-router-dom';
import { useAuth } from '../../context/useAuth';

const ProtectedRoute = ({ children, requiredRoles = [] }) => {
    const { isAuthenticated, isLoading, signedOut, hasRole, mustChangePassword } = useAuth();
    const location = useLocation();

    // Show loading state while checking authentication
    if (isLoading) {
        return (
            <div className="loader-container" style={{ height: '100vh' }}>
                <div className="loader"></div>
            </div>
        );
    }

    // Redirect to login if not authenticated
    if (!isAuthenticated) {
        // Remember where they were headed, so a link opened while signed out
        // lands there after login. Not after a sign-out: this page re-renders
        // once as the session ends, and keeping its location would send the
        // next person to sign in - maybe someone else - to a page that was
        // never theirs.
        return <Navigate to="/login" state={signedOut ? undefined : { from: location }} replace />;
    }

    // An account on a temporary password may only reach the page that changes
    // it. The API refuses the rest regardless; this keeps the UI honest about it.
    if (mustChangePassword() && location.pathname !== '/profile') {
        return <Navigate to="/profile" replace />;
    }

    // Check for required roles
    if (requiredRoles.length > 0) {
        const hasRequiredRole = requiredRoles.some(role => hasRole(role));

        if (!hasRequiredRole) {
            // User doesn't have required role - redirect to dashboard
            return <Navigate to="/dashboard" replace />;
        }
    }

    return children;
};

export default ProtectedRoute;
