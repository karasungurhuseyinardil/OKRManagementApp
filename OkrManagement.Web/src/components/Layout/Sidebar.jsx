/**
 * Sidebar Navigation Component
 * 
 * Premium modern sidebar with glassmorphism effects
 */

import { NavLink, useNavigate } from 'react-router-dom';
import { useAuth } from '../../context/useAuth';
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
    Network
} from 'lucide-react';
import './Sidebar.css';

const Sidebar = () => {
    const { logout, getUserName, getUserEmail, hasRole } = useAuth();
    const navigate = useNavigate();

    const isAdmin = hasRole('Admin');

    const handleLogout = () => {
        logout();
        navigate('/login');
    };

    const navItems = [
        { path: '/dashboard', label: 'Dashboard', icon: LayoutDashboard },
        { path: '/company-okrs', label: 'Company OKRs', icon: Building2 },
        { path: '/team-okrs', label: 'Team OKRs', icon: Users },
        { path: '/organization-tree', label: 'Organization Tree', icon: Network },
        { path: '/my-okrs', label: 'My OKRs', icon: User },
    ];

    // Add admin panel for admin users
    if (isAdmin) {
        navItems.push({ path: '/admin', label: 'Admin Panel', icon: Shield });
    }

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
                        <span className="user-name">{getUserName() || 'User'}</span>
                        <span className="user-email">{getUserEmail() || 'user@example.com'}</span>
                    </div>
                </div>
                <button className="logout-btn" onClick={handleLogout}>
                    <LogOut size={18} />
                    <span>Logout</span>
                </button>
            </div>
        </aside>
    );
};

export default Sidebar;
