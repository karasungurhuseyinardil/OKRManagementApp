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
import { useFeedback } from '../../context/useFeedback';
import { useI18n } from '../../context/useI18n';
import './NotificationBell.css';

const NotificationBell = () => {
    const navigate = useNavigate();
    const location = useLocation();
    const panelRef = useRef(null);

    // The app's own messages - what worked, what failed - kept beside the
    // server's notifications so nothing is lost once it fades from the screen.
    const { localNotifications, markLocalRead, markAllLocalRead, notifyError } = useFeedback();
    const { t, language } = useI18n();
    const localUnread = localNotifications.filter((n) => !n.isRead).length;

    const [serverNotifications, setServerNotifications] = useState([]);
    const [serverUnread, setServerUnread] = useState(0);
    const unreadCount = serverUnread + localUnread;

    const notifications = [...serverNotifications, ...localNotifications]
        .sort((a, b) => new Date(b.createdDate) - new Date(a.createdDate))
        .slice(0, 30);
    const [isOpen, setIsOpen] = useState(false);
    const [loading, setLoading] = useState(false);

    const refreshCount = useCallback(async () => {
        try {
            setServerUnread(await notificationService.getUnreadCount());
        } catch {
            setServerUnread(0);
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
            setServerNotifications(await notificationService.getMine({ take: 20 }));
        } catch (err) {
            console.error('Error loading notifications:', err);

            // An empty panel would read as "nothing happened", which is a
            // different thing from "we could not read it".
            setServerNotifications([]);
            notifyError('topBar.loadFailed');
        } finally {
            setLoading(false);
        }
    };

    const handleOpenNotification = async (notification) => {
        setIsOpen(false);

        // An app message has no page to open; reading it is all there is.
        if (notification.local) {
            markLocalRead(notification.id);
            return;
        }

        if (!notification.isRead) {
            try {
                await notificationService.markAsRead(notification.id);
                await refreshCount();
            } catch (err) {
                console.error('Error marking notification as read:', err);
                notifyError('topBar.markReadFailed');
            }
        }

        if (notification.link) {
            navigate(notification.link);
        }
    };

    const handleMarkAllRead = async () => {
        markAllLocalRead();

        if (serverUnread === 0) return;

        try {
            await notificationService.markAllAsRead();
            setServerNotifications((current) => current.map((n) => ({ ...n, isRead: true })));
            await refreshCount();
        } catch (err) {
            console.error('Error marking all notifications as read:', err);
            notifyError('topBar.markAllReadFailed');
        }
    };

    const formatDate = (value) =>
        value
            ? new Date(value).toLocaleDateString(language === 'tr' ? 'tr-TR' : 'en-US', {
                month: 'short',
                day: 'numeric'
            })
            : '';

    return (
        <div className="notification-bell" ref={panelRef}>
            <button
                className="notification-trigger"
                onClick={togglePanel}
                title={t('topBar.notifications')}
                aria-label={unreadCount > 0
                    ? t('topBar.notificationsWithUnread', { count: unreadCount })
                    : t('topBar.notifications')}
            >
                <Bell size={18} />
                {unreadCount > 0 && (
                    <span className="notification-count">{unreadCount > 99 ? '99+' : unreadCount}</span>
                )}
            </button>

            {isOpen && (
                <div className="notification-panel">
                    <div className="notification-panel-header">
                        <span>{t('topBar.notifications')}</span>
                        {unreadCount > 0 && (
                            <button className="btn btn-xs btn-ghost" onClick={handleMarkAllRead}>
                                <CheckCheck size={14} />
                                {t('topBar.markAllRead')}
                            </button>
                        )}
                    </div>

                    {loading ? (
                        <div className="notification-empty">{t('common.loading')}</div>
                    ) : notifications.length > 0 ? (
                        <ul className="notification-list">
                            {notifications.map((notification) => (
                                <li key={notification.id}>
                                    <button
                                        className={`notification-item ${notification.isRead ? '' : 'unread'} ${notification.local ? `local-${notification.type}` : ''}`}
                                        onClick={() => handleOpenNotification(notification)}
                                    >
                                        <span className="notification-message">
                                            {/* A message of our own is kept as a key; one the
                                                API worded is already a sentence, and t() hands
                                                back what it does not recognise. */}
                                            {notification.local
                                                ? t(notification.message, notification.params)
                                                : notification.message}
                                        </span>
                                        <span className="notification-date">{formatDate(notification.createdDate)}</span>
                                    </button>
                                </li>
                            ))}
                        </ul>
                    ) : (
                        <div className="notification-empty">{t('topBar.nothingHere')}</div>
                    )}
                </div>
            )}
        </div>
    );
};

export default NotificationBell;
