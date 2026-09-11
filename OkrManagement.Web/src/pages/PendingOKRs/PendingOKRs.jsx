/**
 * Pending OKRs Page
 *
 * Key results other people have suggested to the signed-in user. Accepting one
 * turns it into an objective of theirs; rejecting one drops it.
 */

import { useState, useEffect, useCallback } from 'react';
import { useAuth } from '../../context/useAuth';
import { suggestionService } from '../../services';
import {
    Inbox,
    RefreshCw,
    AlertCircle,
    Check,
    X,
    UserCheck
} from 'lucide-react';
import './PendingOKRs.css';

const PendingOKRs = () => {
    const { getUserId } = useAuth();

    const [suggestions, setSuggestions] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState(null);
    const [actingOnId, setActingOnId] = useState(null);

    const fetchSuggestions = useCallback(async () => {
        const userId = getUserId();
        if (!userId) {
            setSuggestions([]);
            setLoading(false);
            return;
        }

        setLoading(true);
        setError(null);

        try {
            const data = await suggestionService.getPending(userId);
            setSuggestions(data);
        } catch (err) {
            console.error('Error fetching pending suggestions:', err);
            setError('Failed to load pending OKRs. Please try again.');
        } finally {
            setLoading(false);
        }
    }, [getUserId]);

    useEffect(() => {
        fetchSuggestions();
    }, [fetchSuggestions]);

    const handleApprove = async (suggestionId) => {
        setActingOnId(suggestionId);
        setError(null);
        try {
            await suggestionService.approve(suggestionId);
            await fetchSuggestions();
        } catch (err) {
            console.error('Error approving suggestion:', err);
            // An OKR accepted in another tab answers 409 with its own reason.
            setError(err.response?.data?.message || 'Failed to accept this OKR. Please try again.');
        } finally {
            setActingOnId(null);
        }
    };

    const handleDecline = async (suggestionId) => {
        if (!window.confirm('Reject this OKR?')) return;

        setActingOnId(suggestionId);
        setError(null);
        try {
            await suggestionService.decline(suggestionId);
            await fetchSuggestions();
        } catch (err) {
            console.error('Error declining suggestion:', err);
            setError(err.response?.data?.message || 'Failed to reject this OKR. Please try again.');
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
                        Pending OKRs
                    </h1>
                    <button
                        className="btn btn-secondary"
                        onClick={fetchSuggestions}
                        disabled={loading}
                    >
                        <RefreshCw size={18} />
                        Refresh
                    </button>
                </div>
                <p className="page-subtitle">
                    Key results your manager suggested. Accepting one adds it to your OKRs.
                </p>
            </div>

            {/* Error Message */}
            {error && (
                <div className="error-message">
                    <AlertCircle size={20} />
                    <span>{error}</span>
                    <button
                        className="btn btn-sm btn-ghost"
                        onClick={() => setError(null)}
                    >
                        <X size={16} />
                    </button>
                </div>
            )}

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
                                    From {suggestion.senderFullName || 'Unknown'}
                                </span>
                            </div>
                            <div className="suggestion-actions">
                                <button
                                    className="btn btn-sm btn-success"
                                    onClick={() => handleApprove(suggestion.suggestionId)}
                                    disabled={actingOnId === suggestion.suggestionId}
                                >
                                    <Check size={14} />
                                    Accept
                                </button>
                                <button
                                    className="btn btn-sm btn-ghost"
                                    onClick={() => handleDecline(suggestion.suggestionId)}
                                    disabled={actingOnId === suggestion.suggestionId}
                                >
                                    <X size={14} />
                                    Reject
                                </button>
                            </div>
                        </div>
                    ))}
                </div>
            ) : (
                <div className="empty-state card">
                    <Inbox size={48} />
                    <h3>Nothing Pending</h3>
                    <p>You have no OKRs waiting for a decision.</p>
                </div>
            )}
        </div>
    );
};

export default PendingOKRs;
