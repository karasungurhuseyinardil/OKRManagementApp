/**
 * Notification Bell
 *
 * Sits in the top bar. Shows how many notifications are unread and opens a
 * panel with the most recent ones; opening one marks it read and follows its
 * link.
 */

import { useState, useEffect, useCallback, useRef } from 'react';
import { useNavigate, useLocation } from 'react-router-dom';
import { Bell, CheckCheck } from 'lucide-react';
import { notificationService } from '../../services';
import './NotificationBell.css';

const NotificationBell = () => {
    const navigate = useNavigate();
    const location = useLocation();
    const panelRef = useRef(null);

    const [notifications, setNotifications] = useState([]);
    const [unreadCount, setUnreadCount] = useState(0);
    const [isOpen, setIsOpen] = useState(false);
    const [loading, setLoading] = useState(false);

    const refreshCount = useCallback(async () => {
        try {
            setUnreadCount(await notificationService.getUnreadCount());
        } catch {
            setUnreadCount(0);
        }
    }, []);

    // The count is cheap; re-read it on every navigation rather than polling.
    useEffect(() => {
        refreshCount();
    }, [refreshCount, location.pathname]);

    // Clicking anywhere else closes the panel.
    useEffect(() => {
        if (!isOpen) return undefined;

        const handleClickOutside = (event) => {
            if (panelRef.current && !panelRef.current.contains(event.target)) {
                setIsOpen(false);
            }
        };

        document.addEventListener('mousedown', handleClickOutside);
        return () => document.removeEventListener('mousedown', handleClickOutside);
    }, [isOpen]);

    const togglePanel = async () => {
        if (isOpen) {
            setIsOpen(false);
            return;
        }

        setIsOpen(true);
        setLoading(true);
        try {
            setNotifications(await notificationService.getMine({ take: 20 }));
        } catch (err) {
            console.error('Error loading notifications:', err);
            setNotifications([]);
        } finally {
            setLoading(false);
        }
    };

    const handleOpenNotification = async (notification) => {
        setIsOpen(false);

        if (!notification.isRead) {
            try {
                await notificationService.markAsRead(notification.id);
                await refreshCount();
            } catch (err) {
                console.error('Error marking notification as read:', err);
            }
        }

        if (notification.link) {
            navigate(notification.link);
        }
    };

    const handleMarkAllRead = async () => {
        try {
            await notificationService.markAllAsRead();
            setNotifications((current) => current.map((n) => ({ ...n, isRead: true })));
            await refreshCount();
        } catch (err) {
            console.error('Error marking all notifications as read:', err);
        }
    };

    const formatDate = (value) =>
        value ? new Date(value).toLocaleDateString('en-US', { month: 'short', day: 'numeric' }) : '';

    return (
        <div className="notification-bell" ref={panelRef}>
            <button
                className="notification-trigger"
                onClick={togglePanel}
                title="Notifications"
                aria-label={`Notifications${unreadCount > 0 ? `, ${unreadCount} unread` : ''}`}
            >
                <Bell size={18} />
                {unreadCount > 0 && (
                    <span className="notification-count">{unreadCount > 99 ? '99+' : unreadCount}</span>
                )}
            </button>

            {isOpen && (
                <div className="notification-panel">
                    <div className="notification-panel-header">
                        <span>Notifications</span>
                        {unreadCount > 0 && (
                            <button className="btn btn-xs btn-ghost" onClick={handleMarkAllRead}>
                                <CheckCheck size={14} />
                                Mark all read
                            </button>
                        )}
                    </div>

                    {loading ? (
                        <div className="notification-empty">Loading...</div>
                    ) : notifications.length > 0 ? (
                        <ul className="notification-list">
                            {notifications.map((notification) => (
                                <li key={notification.id}>
                                    <button
                                        className={`notification-item ${notification.isRead ? '' : 'unread'}`}
                                        onClick={() => handleOpenNotification(notification)}
                                    >
                                        <span className="notification-message">{notification.message}</span>
                                        <span className="notification-date">{formatDate(notification.createdDate)}</span>
                                    </button>
                                </li>
                            ))}
                        </ul>
                    ) : (
                        <div className="notification-empty">Nothing here yet.</div>
                    )}
                </div>
            )}
        </div>
    );
};

export default NotificationBell;
