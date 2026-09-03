/**
 * Protected Route Component
 * 
 * Wraps routes that require authentication.
 * Redirects to login page if user is not authenticated.
 */

import { Navigate, useLocation } from 'react-router-dom';
import { useAuth } from '../../context/useAuth';

const ProtectedRoute = ({ children, requiredRoles = [] }) => {
    const { isAuthenticated, isLoading, hasRole, mustChangePassword } = useAuth();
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
        // Save the attempted URL for redirecting after login
        return <Navigate to="/login" state={{ from: location }} replace />;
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
