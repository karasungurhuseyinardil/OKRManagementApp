/**
 * Feedback Provider
 *
 * Every message the app gives - an action that worked, one that failed - shows
 * on screen for a moment and is kept in the notification box, so nothing is
 * lost when it fades. Confirmations are asked in the app instead of in the
 * browser's own dialog.
 *
 * The kept messages live in this browser, one list per user: they describe
 * what happened on this screen, not something the server needs to know.
 *
 * A message is kept as its key and values, never as the finished sentence, so
 * the box reads in whatever language is chosen now rather than the one that was
 * chosen when it happened. A message the API worded - those arrive as sentences
 * - is kept as it came: t() hands back anything it does not recognise.
 */

import { useState, useCallback, useRef, useMemo, useEffect } from 'react';
import { CheckCircle2, AlertCircle, Info, X } from 'lucide-react';
import { FeedbackContext } from './feedbackContext';
import { useAuth } from './useAuth';
import { useI18n } from './useI18n';
import '../components/Feedback/Feedback.css';

const MAX_KEPT = 50;
const MAX_ON_SCREEN = 4;

// Errors stay longer: they usually ask the reader to do something.
const TOAST_MILLISECONDS = { success: 4000, info: 5000, error: 8000 };

const TOAST_ICONS = { success: CheckCircle2, error: AlertCircle, info: Info };

const storageKey = (userId) => `okr-local-notifications:${userId}`;

const readKept = (userId) => {
    if (!userId) return [];

    try {
        const parsed = JSON.parse(localStorage.getItem(storageKey(userId)) ?? '[]');
        return Array.isArray(parsed) ? parsed : [];
    } catch {
        return [];
    }
};

let sequence = 0;
const nextId = () => `local-${Date.now()}-${++sequence}`;

export const FeedbackProvider = ({ children }) => {
    const { getUserId } = useAuth();
    const { t } = useI18n();
    const userId = getUserId();

    const [toasts, setToasts] = useState([]);
    const [kept, setKept] = useState(() => readKept(userId));
    const [pendingConfirm, setPendingConfirm] = useState(null);
    const timers = useRef(new Map());

    useEffect(() => {
        if (!userId) return;

        try {
            localStorage.setItem(storageKey(userId), JSON.stringify(kept.slice(0, MAX_KEPT)));
        } catch {
            // Storage full or blocked: the box simply forgets older messages.
        }
    }, [userId, kept]);

    useEffect(() => {
        const pending = timers.current;
        return () => pending.forEach((timer) => clearTimeout(timer));
    }, []);

    const dismiss = useCallback((id) => {
        setToasts((current) => current.filter((toast) => toast.id !== id));

        const timer = timers.current.get(id);
        if (timer) {
            clearTimeout(timer);
            timers.current.delete(id);
        }
    }, []);

    const notify = useCallback((type, message, params) => {
        // A page clearing its message used to pass null; that is not news.
        if (!message) return;

        const id = nextId();
        const entry = { id, type, message, params };

        setToasts((current) => [...current, entry].slice(-MAX_ON_SCREEN));
        timers.current.set(id, setTimeout(() => dismiss(id), TOAST_MILLISECONDS[type] ?? 5000));

        setKept((current) => [
            { ...entry, createdDate: new Date().toISOString(), isRead: false, local: true },
            ...current
        ].slice(0, MAX_KEPT));
    }, [dismiss]);

    const markLocalRead = useCallback((id) => {
        setKept((current) => current.map((item) => (item.id === id ? { ...item, isRead: true } : item)));
    }, []);

    const markAllLocalRead = useCallback(() => {
        setKept((current) => current.map((item) => ({ ...item, isRead: true })));
    }, []);

    const confirm = useCallback((options) => new Promise((resolve) => {
        setPendingConfirm({ ...options, resolve });
    }), []);

    const settleConfirm = (answer) => {
        pendingConfirm?.resolve(answer);
        setPendingConfirm(null);
    };

    // Stable, so pages can list them as effect dependencies without re-running
    // every time a message is added.
    const notifySuccess = useCallback((message, params) => notify('success', message, params), [notify]);
    const notifyError = useCallback((message, params) => notify('error', message, params), [notify]);
    const notifyInfo = useCallback((message, params) => notify('info', message, params), [notify]);

    const value = useMemo(() => ({
        notifySuccess,
        notifyError,
        notifyInfo,
        confirm,
        localNotifications: kept,
        markLocalRead,
        markAllLocalRead
    }), [notifySuccess, notifyError, notifyInfo, confirm, kept, markLocalRead, markAllLocalRead]);

    return (
        <FeedbackContext.Provider value={value}>
            {children}

            <div className="feedback-toast-region" role="status" aria-live="polite">
                {toasts.map((toast) => {
                    const Icon = TOAST_ICONS[toast.type] ?? Info;

                    return (
                        <div key={toast.id} className={`feedback-toast feedback-toast-${toast.type}`}>
                            <Icon size={18} className="feedback-toast-icon" />
                            <span className="feedback-toast-message">
                                {t(toast.message, toast.params)}
                            </span>
                            <button
                                className="btn btn-ghost btn-icon btn-xs feedback-toast-close"
                                onClick={() => dismiss(toast.id)}
                                aria-label={t('common.dismiss')}
                            >
                                <X size={14} />
                            </button>
                        </div>
                    );
                })}
            </div>

            {pendingConfirm && (
                <div className="modal-overlay" onClick={() => settleConfirm(false)}>
                    <div
                        className="modal-content modal-sm confirm-dialog"
                        role="alertdialog"
                        aria-labelledby="confirm-dialog-title"
                        onClick={(e) => e.stopPropagation()}
                    >
                        <div className="modal-header">
                            <h2 id="confirm-dialog-title">{pendingConfirm.title}</h2>
                        </div>
                        {pendingConfirm.message && (
                            <div className="modal-body">
                                <p className="confirm-message">{pendingConfirm.message}</p>
                            </div>
                        )}
                        <div className="modal-footer">
                            <button
                                type="button"
                                className="btn btn-secondary"
                                onClick={() => settleConfirm(false)}
                            >
                                {pendingConfirm.cancelLabel ?? t('common.cancel')}
                            </button>
                            <button
                                type="button"
                                className={`btn ${pendingConfirm.danger ? 'btn-danger' : 'btn-primary'}`}
                                onClick={() => settleConfirm(true)}
                                autoFocus
                            >
                                {pendingConfirm.confirmLabel ?? t('common.confirm')}
                            </button>
                        </div>
                    </div>
                </div>
            )}
        </FeedbackContext.Provider>
    );
};

export default FeedbackProvider;
