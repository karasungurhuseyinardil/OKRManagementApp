/**
 * Pending OKRs Page
 *
 * Key results other people have suggested to the signed-in user. Accepting one
 * turns it into an objective of theirs; rejecting one drops it.
 */

import { useState, useEffect, useCallback } from 'react';
import { useAuth } from '../../context/useAuth';
import { useFeedback } from '../../context/useFeedback';
import { useI18n } from '../../context/useI18n';
import { suggestionService } from '../../services';
import {
    Inbox,
    RefreshCw,
    Check,
    X,
    UserCheck
} from 'lucide-react';
import './PendingOKRs.css';

const PendingOKRs = () => {
    const { getUserId } = useAuth();

    const [suggestions, setSuggestions] = useState([]);
    const [loading, setLoading] = useState(true);
    const { notifyError, confirm } = useFeedback();
    const { t } = useI18n();
    const [actingOnId, setActingOnId] = useState(null);

    const fetchSuggestions = useCallback(async () => {
        const userId = getUserId();
        if (!userId) {
            setSuggestions([]);
            setLoading(false);
            return;
        }

        setLoading(true);

        try {
            const data = await suggestionService.getPending(userId);
            setSuggestions(data);
        } catch (err) {
            console.error('Error fetching pending suggestions:', err);
            notifyError(t('pending.loadFailed'));
        } finally {
            setLoading(false);
        }
    }, [getUserId, notifyError, t]);

    useEffect(() => {
        fetchSuggestions();
    }, [fetchSuggestions]);

    const handleApprove = async (suggestionId) => {
        setActingOnId(suggestionId);
        try {
            await suggestionService.approve(suggestionId);
            await fetchSuggestions();
        } catch (err) {
            console.error('Error approving suggestion:', err);
            // An OKR accepted in another tab answers 409 with its own reason.
            notifyError(err.response?.data?.message || t('pending.acceptFailed'));
        } finally {
            setActingOnId(null);
        }
    };

    const handleDecline = async (suggestionId) => {
        const confirmed = await confirm({
            title: t('pending.confirmTitle'),
            message: t('pending.confirmMessage'),
            confirmLabel: t('pending.reject'),
            danger: true
        });
        if (!confirmed) return;

        setActingOnId(suggestionId);
        try {
            await suggestionService.decline(suggestionId);
            await fetchSuggestions();
        } catch (err) {
            console.error('Error declining suggestion:', err);
            notifyError(err.response?.data?.message || t('pending.rejectFailed'));
        } finally {
            setActingOnId(null);
        }
    };

    return (
        <div className="pending-okrs-page animate-fadeIn">
            {/* Page Header */}
            <div className="page-header">
                <div className="page-title-row">
                    <h1 className="page-title">
                        <Inbox size={32} className="title-icon" />
                        {t('pending.title')}
                    </h1>
                    <button
                        className="btn btn-secondary"
                        onClick={fetchSuggestions}
                        disabled={loading}
                    >
                        <RefreshCw size={18} />
                        {t('common.refresh')}
                    </button>
                </div>
                <p className="page-subtitle">{t('pending.subtitle')}</p>
            </div>

            {loading ? (
                <div className="loader-container" style={{ minHeight: 200 }}>
                    <div className="loader"></div>
                </div>
            ) : suggestions.length > 0 ? (
                <div className="suggestion-list">
                    {suggestions.map((suggestion) => (
                        <div key={suggestion.suggestionId} className="suggestion-card card">
                            <div className="suggestion-body">
                                <span className="suggestion-title">{suggestion.keyResultTitle}</span>
                                <span className="suggestion-sender">
                                    <UserCheck size={14} />
                                    {t('pending.from', {
                                        name: suggestion.senderFullName || t('pending.unknownSender')
                                    })}
                                </span>
                            </div>
                            <div className="suggestion-actions">
                                <button
                                    className="btn btn-sm btn-success"
                                    onClick={() => handleApprove(suggestion.suggestionId)}
                                    disabled={actingOnId === suggestion.suggestionId}
                                >
                                    <Check size={14} />
                                    {t('pending.accept')}
                                </button>
                                <button
                                    className="btn btn-sm btn-ghost"
                                    onClick={() => handleDecline(suggestion.suggestionId)}
                                    disabled={actingOnId === suggestion.suggestionId}
                                >
                                    <X size={14} />
                                    {t('pending.reject')}
                                </button>
                            </div>
                        </div>
                    ))}
                </div>
            ) : (
                <div className="empty-state card">
                    <Inbox size={48} />
                    <h3>{t('pending.nothingTitle')}</h3>
                    <p>{t('pending.nothingBody')}</p>
                </div>
            )}
        </div>
    );
};

export default PendingOKRs;
