/**
 * Sidebar Navigation Component
 * 
 * Premium modern sidebar with glassmorphism effects
 */

import { useState, useEffect } from 'react';
import { NavLink, useNavigate, useLocation } from 'react-router-dom';
import { useAuth } from '../../context/useAuth';
import { useI18n } from '../../context/useI18n';
import { suggestionService } from '../../services';
import {
    LayoutDashboard,
    Building2,
    Users,
    User,
    LogOut,
    Target,
    ChevronRight,
    Sparkles,
    Shield,
    Network,
    Inbox,
    UserCog,
    BarChart3
} from 'lucide-react';
import { canOpenAdminPanel } from '../../config/permissions';
import './Sidebar.css';

const Sidebar = () => {
    const { logout, getUserName, getUserEmail, hasPermission, getUserId } = useAuth();
    const { t } = useI18n();
    const navigate = useNavigate();
    const location = useLocation();
    const [pendingCount, setPendingCount] = useState(0);

    // Every link follows the permission its page's API checks, never a role
    // name. hasPermission already answers yes to an Admin.
    const canViewReports = hasPermission('Reports.View');
    const canViewTeamOkrs = hasPermission('TeamOKRs.View');
    const canViewOrganizationTree = hasPermission('OrganizationTree.View');

    // Refreshed on navigation, so accepting or rejecting an OKR updates the badge.
    useEffect(() => {
        const userId = getUserId();
        if (!userId) return;

        let cancelled = false;
        suggestionService
            .getPending(userId)
            .then((items) => {
                if (!cancelled) setPendingCount(items.length);
            })
            .catch(() => {
                if (!cancelled) setPendingCount(0);
            });

        return () => {
            cancelled = true;
        };
    }, [getUserId, location.pathname]);

    const handleLogout = () => {
        logout();
        navigate('/login');
    };

    const navItems = [
        { path: '/dashboard', label: t('nav.dashboard'), icon: LayoutDashboard },
        { path: '/company-okrs', label: t('nav.companyOkrs'), icon: Building2 },
        canViewTeamOkrs && { path: '/team-okrs', label: t('nav.teamOkrs'), icon: Users },
        canViewOrganizationTree && { path: '/organization-tree', label: t('nav.organizationTree'), icon: Network },
        canViewReports && { path: '/reports', label: t('nav.reports'), icon: BarChart3 },
        { path: '/my-okrs', label: t('nav.myOkrs'), icon: User },
        { path: '/pending-okrs', label: t('nav.pendingOkrs'), icon: Inbox, badge: pendingCount },
        { path: '/profile', label: t('nav.profile'), icon: UserCog },
        // The panel opens for any one of its tabs, exactly as the page itself does.
        canOpenAdminPanel(hasPermission) && { path: '/admin', label: t('nav.adminPanel'), icon: Shield },
    ].filter(Boolean);

    return (
        <aside className="sidebar">
            {/* Logo / Brand */}
            <div className="sidebar-header">
                <div className="sidebar-logo">
                    <div className="logo-icon">
                        <Target size={28} />
                        <Sparkles size={14} className="logo-sparkle" />
                    </div>
                    <div className="logo-text">
                        <span className="logo-title">OKR</span>
                        <span className="logo-subtitle">Management</span>
                    </div>
                </div>
            </div>

            {/* Navigation */}
            <nav className="sidebar-nav">
                <ul className="nav-list">
                    {navItems.map((item) => (
                        <li key={item.path} className="nav-item">
                            <NavLink
                                to={item.path}
                                className={({ isActive }) =>
                                    `nav-link ${isActive ? 'active' : ''}`
                                }
                            >
                                <item.icon size={20} className="nav-icon" />
                                <span className="nav-label">{item.label}</span>
                                {item.badge > 0 && (
                                    <span className="nav-badge">{item.badge}</span>
                                )}
                                <ChevronRight size={16} className="nav-arrow" />
                            </NavLink>
                        </li>
                    ))}
                </ul>
            </nav>

            {/* User Info & Logout */}
            <div className="sidebar-footer">
                <div className="user-info">
                    <div className="user-avatar">
                        <User size={20} />
                    </div>
                    <div className="user-details">
                        <span className="user-name">{getUserName() || t('common.someone')}</span>
                        {/* No invented address: an account without one shows none. */}
                        {getUserEmail() && <span className="user-email">{getUserEmail()}</span>}
                    </div>
                </div>
                <button className="logout-btn" onClick={handleLogout}>
                    <LogOut size={18} />
                    <span>{t('nav.logout')}</span>
                </button>
            </div>
        </aside>
    );
};

export default Sidebar;
