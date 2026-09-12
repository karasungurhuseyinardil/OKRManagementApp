import { useContext } from 'react';
import { FeedbackContext } from './feedbackContext';

/**
 * Messages and confirmations, in the app rather than in browser dialogs.
 *
 * @returns {{
 *   notifySuccess: (message: string) => void,
 *   notifyError: (message: string) => void,
 *   notifyInfo: (message: string) => void,
 *   confirm: (options: {
 *     title: string,
 *     message?: string,
 *     confirmLabel?: string,
 *     cancelLabel?: string,
 *     danger?: boolean
 *   }) => Promise<boolean>,
 *   localNotifications: Array<object>,
 *   markLocalRead: (id: string) => void,
 *   markAllLocalRead: () => void
 * }}
 */
export const useFeedback = () => {
    const context = useContext(FeedbackContext);

    if (!context) {
        throw new Error('useFeedback must be used within a FeedbackProvider');
    }

    return context;
};
