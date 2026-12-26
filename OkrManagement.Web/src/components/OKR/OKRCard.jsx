/**
 * OKR Card Component
 * 
 * Displays an individual OKR objective with its key results
 * Supports inline progress editing. A save handler that returns false has
 * failed and reported it; the editor then stays open.
 */

import { useState } from 'react';
import {
    Target,
    ChevronDown,
    ChevronUp,
    Calendar,
    TrendingUp,
    User,
    Edit2,
    Trash2,
    Check,
    X,
    Weight,
    History,
    Loader2,
    Building2
} from 'lucide-react';
import ProgressBar from './ProgressBar';
import { formatMeasure, isMeasured } from './measure';
import { keyResultTransactionService } from '../../services';
import { useI18n } from '../../context/useI18n';
import { useFeedback } from '../../context/useFeedback';
import './OKRCard.css';

const OKRCard = ({
    objective,
    onEdit,
    onDelete,
    onProgressUpdate,
    onKeyResultProgressUpdate,
    onKeyResultWeightUpdate,
    onKeyResultEdit,
    onKeyResultDelete,
    onWeightUpdate,
    showActions = true,
    expandable = true,
    canEditProgress = true
}) => {
    const { t, language } = useI18n();
    const { notifyError } = useFeedback();
    const [isExpanded, setIsExpanded] = useState(false);
    const [editingProgress, setEditingProgress] = useState(false);
    const [editingKRProgress, setEditingKRProgress] = useState(null);
    const [editingKRWeight, setEditingKRWeight] = useState(null);
    const [tempKRWeight, setTempKRWeight] = useState(1);
    const [editingWeight, setEditingWeight] = useState(false);
    const [tempProgress, setTempProgress] = useState(objective.progress || 0);
    const [tempKRProgress, setTempKRProgress] = useState(0);
    // As typed, so that a half-written "-" or "1." is not corrected away.
    const [tempKRValue, setTempKRValue] = useState('');
    const [tempWeight, setTempWeight] = useState(objective.weight || 0);
    const [saving, setSaving] = useState(false);

    // Progress rolls up from key results, so editing it by hand only makes
    // sense while the objective has none.
    const progressIsDerived = (objective.keyResults?.length ?? 0) > 0;
    const progressEditable = canEditProgress && !progressIsDerived && Boolean(onProgressUpdate);
    const [openHistoryKrId, setOpenHistoryKrId] = useState(null);
    const [historyByKrId, setHistoryByKrId] = useState({});
    const [historyLoadingKrId, setHistoryLoadingKrId] = useState(null);
    // Which key result's history could not be read. Kept apart from an
    // empty history, because they are not the same thing to a reader.
    const [historyFailedKrId, setHistoryFailedKrId] = useState(null);

    const formatDate = (dateString) => {
        if (!dateString) return 'N/A';
        return new Date(dateString).toLocaleDateString(language === 'tr' ? 'tr-TR' : 'en-US', {
            year: 'numeric',
            month: 'short',
            day: 'numeric'
        });
    };

    const getStatusBadge = (statusId) => {
        const statuses = {
            1: { label: t('okrCard.statusInProgress'), class: 'badge-primary' },
            2: { label: t('okrCard.statusCompleted'), class: 'badge-success' },
            3: { label: t('okrCard.statusCancelled'), class: 'badge-danger' },
            default: { label: t('okrCard.statusNotStarted'), class: 'badge-warning' }
        };
        return statuses[statusId] || statuses.default;
    };

    const handleProgressEdit = () => {
        setTempProgress(objective.progress || 0);
        setEditingProgress(true);
    };

    const handleProgressSave = async () => {
        if (onProgressUpdate) {
            setSaving(true);
            try {
                // The page has said what went wrong; keep what was typed.
                if (await onProgressUpdate(objective.id, tempProgress) === false) return;
                setEditingProgress(false);
            } catch (err) {
                console.error('Error updating progress:', err);
            } finally {
                setSaving(false);
            }
        } else {
            setEditingProgress(false);
        }
    };

    const handleProgressCancel = () => {
        setTempProgress(objective.progress || 0);
        setEditingProgress(false);
    };

    const handleKRProgressEdit = (kr) => {
        setTempKRProgress(kr.progress || 0);
        setTempKRValue(String(kr.currentValue ?? kr.startValue ?? 0));
        setEditingKRProgress(kr.id);
    };

    const handleKRProgressSave = async (kr) => {
        const update = isMeasured(kr) ? { value: Number(tempKRValue) } : { progress: tempKRProgress };

        if (onKeyResultProgressUpdate) {
            setSaving(true);
            try {
                if (await onKeyResultProgressUpdate(kr.id, update) === false) return;
                setEditingKRProgress(null);
                // The check-in the caller just recorded is not in the cached history.
                setHistoryByKrId((prev) => {
                    const next = { ...prev };
                    delete next[kr.id];
                    return next;
                });
                if (openHistoryKrId === kr.id) {
                    loadHistory(kr.id);
                }
            } catch (err) {
                console.error('Error updating key result progress:', err);
            } finally {
                setSaving(false);
            }
        } else {
            setEditingKRProgress(null);
        }
    };

    const loadHistory = async (krId) => {
        setHistoryLoadingKrId(krId);
        setHistoryFailedKrId(null);
        try {
            const entries = await keyResultTransactionService.getByKeyResultId(krId);
            setHistoryByKrId((prev) => ({ ...prev, [krId]: entries }));
        } catch (err) {
            console.error('Error loading key result history:', err);

            // Not an empty history: saying "no check-ins" here would be a
            // different fact from "we could not read them".
            setHistoryFailedKrId(krId);
            notifyError('okrCard.historyFailed');
        } finally {
            setHistoryLoadingKrId(null);
        }
    };

    // Fetched on first open and kept, so reopening a panel costs no request.
    const handleHistoryToggle = (krId) => {
        if (openHistoryKrId === krId) {
            setOpenHistoryKrId(null);
            return;
        }

        setOpenHistoryKrId(krId);
        if (!historyByKrId[krId]) {
            loadHistory(krId);
        }
    };

    const handleKRProgressCancel = () => {
        setTempKRProgress(0);
        setEditingKRProgress(null);
    };

    const handleKRWeightEdit = (kr) => {
        setTempKRWeight(kr.weight || 1);
        setEditingKRWeight(kr.id);
    };

    const handleKRWeightSave = async (krId) => {
        if (onKeyResultWeightUpdate) {
            setSaving(true);
            try {
                if (await onKeyResultWeightUpdate(krId, tempKRWeight) === false) return;
                setEditingKRWeight(null);
            } catch (err) {
                console.error('Error updating key result weight:', err);
            } finally {
                setSaving(false);
            }
        } else {
            setEditingKRWeight(null);
        }
    };

    const handleKRWeightCancel = () => {
        setEditingKRWeight(null);
    };

    // Weight editing handlers
    const handleWeightEdit = (e) => {
        e.stopPropagation();
        setTempWeight(objective.weight || 0);
        setEditingWeight(true);
    };

    const handleWeightSave = async (e) => {
        e.stopPropagation();
        if (onWeightUpdate) {
            setSaving(true);
            try {
                if (await onWeightUpdate(objective.id, tempWeight) === false) return;
                setEditingWeight(false);
            } catch (err) {
                console.error('Error updating weight:', err);
            } finally {
                setSaving(false);
            }
        } else {
            setEditingWeight(false);
        }
    };

    const handleWeightCancel = (e) => {
        e.stopPropagation();
        setTempWeight(objective.weight || 0);
        setEditingWeight(false);
    };

    const status = getStatusBadge(objective.statusId);

    return (
        <div className="okr-card card">
            <div className="okr-card-header">
                <div className="okr-card-info">
                    <div className="okr-icon">
                        <Target size={20} />
                    </div>
                    <div className="okr-details">
                        <h4 className="okr-title">{objective.title}</h4>
                        <div className="okr-meta">
                            {objective.createdByUserName && (
                                <span className="okr-meta-item">
                                    <User size={14} />
                                    {objective.createdByUserName}
                                </span>
                            )}
                            <span className="okr-meta-item">
                                <Calendar size={14} />
                                {formatDate(objective.createdDate)}
                            </span>
                            {objective.companyObjectiveTitle && (
                                <span className="okr-meta-item" title={t('okrCard.countsTowards')}>
                                    <Building2 size={14} />
                                    {objective.companyObjectiveTitle}
                                </span>
                            )}
                            {editingWeight ? (
                                <span className="okr-meta-item weight-edit-inline" onClick={(e) => e.stopPropagation()}>
                                    <Weight size={14} />
                                    <input
                                        type="number"
                                        className="weight-input-inline"
                                        value={tempWeight}
                                        onChange={(e) => setTempWeight(Math.max(0, Math.min(100, parseInt(e.target.value) || 0)))}
                                        min="1"
                                        max="100"
                                        autoFocus
                                        onKeyDown={(e) => {
                                            if (e.key === 'Enter') handleWeightSave(e);
                                            if (e.key === 'Escape') handleWeightCancel(e);
                                        }}
                                    />
                                    <button
                                        className="btn btn-xs btn-success weight-action-btn"
                                        onClick={handleWeightSave}
                                        disabled={saving}
                                        title={t('common.save')}
                                    >
                                        <Check size={12} />
                                    </button>
                                    <button
                                        className="btn btn-xs btn-ghost weight-action-btn"
                                        onClick={handleWeightCancel}
                                        disabled={saving}
                                        title={t('common.cancel')}
                                    >
                                        <X size={12} />
                                    </button>
                                </span>
                            ) : (
                                <span
                                    className={`okr-meta-item ${onWeightUpdate ? 'weight-editable' : ''}`}
                                    onClick={onWeightUpdate ? handleWeightEdit : undefined}
                                    title={onWeightUpdate ? t('okrCard.clickToEditWeight') : ''}
                                >
                                    <TrendingUp size={14} />
                                    {t('okrCard.weightLabel', { weight: objective.weight })}
                                    {onWeightUpdate && (
                                        <Edit2 size={10} className="weight-edit-icon" />
                                    )}
                                </span>
                            )}
                        </div>
                    </div>
                </div>

                <div className="okr-card-actions">
                    <span className={`badge ${status.class}`}>
                        {status.label}
                    </span>

                    {showActions && (
                        <div className="action-buttons">
                            {onEdit && (
                                <button
                                    className="btn btn-ghost btn-icon btn-sm"
                                    onClick={() => onEdit(objective)}
                                    title={t('common.edit')}
                                >
                                    <Edit2 size={16} />
                                </button>
                            )}
                            {onDelete && (
                                <button
                                    className="btn btn-ghost btn-icon btn-sm"
                                    onClick={() => onDelete(objective.id)}
                                    title={t('common.delete')}
                                >
                                    <Trash2 size={16} />
                                </button>
                            )}
                        </div>
                    )}

                    {expandable && objective.keyResults?.length > 0 && (
                        <button
                            className="btn btn-ghost btn-icon btn-sm expand-btn"
                            onClick={() => setIsExpanded(!isExpanded)}
                        >
                            {isExpanded ? <ChevronUp size={20} /> : <ChevronDown size={20} />}
                        </button>
                    )}
                </div>
            </div>

            {/* Progress Section - Editable */}
            <div className="okr-card-progress">
                {editingProgress ? (
                    <div className="progress-edit-container">
                        <div className="progress-slider-row">
                            <input
                                type="range"
                                min="0"
                                max="100"
                                value={tempProgress}
                                onChange={(e) => setTempProgress(parseInt(e.target.value))}
                                className="progress-slider"
                            />
                            <span className="progress-value-label">{tempProgress}%</span>
                        </div>
                        <div className="progress-edit-actions">
                            <button
                                className="btn btn-sm btn-success"
                                onClick={handleProgressSave}
                                disabled={saving}
                                title={t('common.save')}
                            >
                                <Check size={14} />
                            </button>
                            <button
                                className="btn btn-sm btn-ghost"
                                onClick={handleProgressCancel}
                                disabled={saving}
                                title={t('common.cancel')}
                            >
                                <X size={14} />
                            </button>
                        </div>
                    </div>
                ) : (
                    <div
                        className={`progress-display ${progressEditable ? 'editable' : ''}`}
                        onClick={() => progressEditable && handleProgressEdit()}
                        title={progressEditable
                            ? t('okrCard.clickToEditProgress')
                            : progressIsDerived ? t('okrCard.averagedFromKeyResults') : ''}
                    >
                        <ProgressBar
                            value={objective.progress || 0}
                            size="md"
                        />
                        {progressEditable && (
                            <span className="edit-hint">
                                <Edit2 size={12} />
                            </span>
                        )}
                        {progressIsDerived && (
                            <span className="derived-hint">{t('okrCard.fromKeyResults')}</span>
                        )}
                    </div>
                )}
            </div>

            {/* Key Results Section */}
            {expandable && isExpanded && objective.keyResults?.length > 0 && (
                <div className="key-results-section">
                    <h5 className="key-results-title">{t('okrCard.keyResults')}</h5>
                    <div className="key-results-list">
                        {objective.keyResults.map((kr) => (
                            <div key={kr.id} className="key-result-item">
                                <div className="kr-info">
                                    <span className="kr-title">{kr.title}</span>
                                    <span className="kr-date">
                                        {t('okrCard.target', { date: formatDate(kr.targetDate) })}
                                    </span>
                                    {editingKRWeight === kr.id ? (
                                        <span className="kr-weight-edit">
                                            <input
                                                type="number"
                                                className="kr-weight-input"
                                                value={tempKRWeight}
                                                onChange={(e) => setTempKRWeight(
                                                    Math.max(1, Math.min(100, parseInt(e.target.value) || 1))
                                                )}
                                                min="1"
                                                max="100"
                                                autoFocus
                                                onKeyDown={(e) => {
                                                    if (e.key === 'Enter') handleKRWeightSave(kr.id);
                                                    if (e.key === 'Escape') handleKRWeightCancel();
                                                }}
                                            />
                                            <button
                                                className="btn btn-xs btn-success"
                                                onClick={() => handleKRWeightSave(kr.id)}
                                                disabled={saving}
                                                title={t('common.save')}
                                            >
                                                <Check size={12} />
                                            </button>
                                            <button
                                                className="btn btn-xs btn-ghost"
                                                onClick={handleKRWeightCancel}
                                                disabled={saving}
                                                title={t('common.cancel')}
                                            >
                                                <X size={12} />
                                            </button>
                                        </span>
                                    ) : (
                                        <button
                                            className={`kr-weight ${canEditProgress && onKeyResultWeightUpdate ? 'editable' : ''}`}
                                            onClick={() => canEditProgress && onKeyResultWeightUpdate && handleKRWeightEdit(kr)}
                                            disabled={!canEditProgress || !onKeyResultWeightUpdate}
                                            title={canEditProgress && onKeyResultWeightUpdate
                                                ? t('okrCard.shareEditable')
                                                : t('okrCard.shareStatic')}
                                        >
                                            &times;{kr.weight || 1}
                                        </button>
                                    )}
                                    <button
                                        className={`btn btn-ghost btn-icon btn-xs kr-history-btn ${openHistoryKrId === kr.id ? 'active' : ''}`}
                                        onClick={() => handleHistoryToggle(kr.id)}
                                        title={t('okrCard.progressHistory')}
                                    >
                                        <History size={14} />
                                    </button>
                                    {onKeyResultEdit && (
                                        <button
                                            className="btn btn-ghost btn-icon btn-xs kr-history-btn"
                                            onClick={() => onKeyResultEdit(kr)}
                                            title={t('okrCard.editKeyResult')}
                                        >
                                            <Edit2 size={14} />
                                        </button>
                                    )}
                                    {onKeyResultDelete && (
                                        <button
                                            className="btn btn-ghost btn-icon btn-xs kr-history-btn"
                                            onClick={() => onKeyResultDelete(kr)}
                                            title={t('okrCard.deleteKeyResult')}
                                        >
                                            <Trash2 size={14} />
                                        </button>
                                    )}
                                </div>
                                {isMeasured(kr) && (
                                    <div className="kr-measure">
                                        {/* While others hold it, its progress is theirs and the value here stands still. */}
                                        {!kr.isProgressDerived && (
                                            <strong>{formatMeasure(kr.currentValue, kr.unit, language)}</strong>
                                        )}
                                        <span>
                                            {t('okrCard.measureRange', {
                                                start: formatMeasure(kr.startValue, kr.unit, language),
                                                target: formatMeasure(kr.targetValue, kr.unit, language)
                                            })}
                                        </span>
                                    </div>
                                )}
                                <div className="kr-progress">
                                    {editingKRProgress === kr.id ? (
                                        <div className="kr-progress-edit">
                                            {isMeasured(kr) ? (
                                                <>
                                                    <input
                                                        type="number"
                                                        step="any"
                                                        className="kr-value-input"
                                                        aria-label={t('okrCard.currentValue')}
                                                        value={tempKRValue}
                                                        onChange={(e) => setTempKRValue(e.target.value)}
                                                        autoFocus
                                                        onKeyDown={(e) => {
                                                            if (e.key === 'Enter' && tempKRValue !== '') handleKRProgressSave(kr);
                                                            if (e.key === 'Escape') handleKRProgressCancel();
                                                        }}
                                                    />
                                                    {kr.unit && <span className="kr-progress-value">{kr.unit}</span>}
                                                </>
                                            ) : (
                                                <>
                                                    <input
                                                        type="range"
                                                        min="0"
                                                        max="100"
                                                        value={tempKRProgress}
                                                        onChange={(e) => setTempKRProgress(parseInt(e.target.value))}
                                                        className="progress-slider-sm"
                                                    />
                                                    <span className="kr-progress-value">{tempKRProgress}%</span>
                                                </>
                                            )}
                                            <button
                                                className="btn btn-xs btn-success"
                                                onClick={() => handleKRProgressSave(kr)}
                                                disabled={saving || (isMeasured(kr) && tempKRValue === '')}
                                                title={t('common.save')}
                                            >
                                                <Check size={12} />
                                            </button>
                                            <button
                                                className="btn btn-xs btn-ghost"
                                                onClick={handleKRProgressCancel}
                                                disabled={saving}
                                                title={t('common.cancel')}
                                            >
                                                <X size={12} />
                                            </button>
                                        </div>
                                    ) : (
                                        <div
                                            className={`kr-progress-display ${canEditProgress && onKeyResultProgressUpdate && !kr.isProgressDerived ? 'editable' : ''}`}
                                            onClick={() => canEditProgress && onKeyResultProgressUpdate && !kr.isProgressDerived && handleKRProgressEdit(kr)}
                                            title={kr.isProgressDerived
                                                ? t('okrCard.averagedFromAssignees')
                                                : canEditProgress && onKeyResultProgressUpdate
                                                    ? t(isMeasured(kr) ? 'okrCard.clickToEditValue' : 'okrCard.clickToEditProgress')
                                                    : ''}
                                        >
                                            <ProgressBar
                                                value={kr.progress || 0}
                                                size="sm"
                                            />
                                            {canEditProgress && onKeyResultProgressUpdate && !kr.isProgressDerived && (
                                                <span className="edit-hint-sm">
                                                    <Edit2 size={10} />
                                                </span>
                                            )}
                                            {kr.isProgressDerived && (
                                                <span className="derived-hint">{t('okrCard.fromAssignees')}</span>
                                            )}
                                        </div>
                                    )}
                                </div>

                                {openHistoryKrId === kr.id && (
                                    <div className="kr-history">
                                        {historyLoadingKrId === kr.id ? (
                                            <div className="kr-history-empty">
                                                <Loader2 size={14} className="spin" /> {t('okrCard.loadingHistory')}
                                            </div>
                                        ) : historyFailedKrId === kr.id ? (
                                            <div className="kr-history-empty">
                                                {t('okrCard.historyFailed')}
                                            </div>
                                        ) : historyByKrId[kr.id]?.length ? (
                                            <ul className="kr-history-list">
                                                {historyByKrId[kr.id].map((entry) => (
                                                    <li key={entry.id} className="kr-history-item">
                                                        <span className="kr-history-rates">
                                                            {entry.startingRate}% &rarr; {entry.endingRate}%
                                                            {entry.value !== null && entry.value !== undefined && (
                                                                <> ({formatMeasure(entry.value, kr.unit, language)})</>
                                                            )}
                                                        </span>
                                                        <span className="kr-history-content">{entry.content}</span>
                                                        <span className="kr-history-meta">
                                                            {entry.updatedByUserFullName || t('okrCard.unknownUser')} &middot; {formatDate(entry.updatedDate)}
                                                        </span>
                                                    </li>
                                                ))}
                                            </ul>
                                        ) : (
                                            <div className="kr-history-empty">{t('okrCard.noCheckIns')}</div>
                                        )}
                                    </div>
                                )}
                            </div>
                        ))}
                    </div>
                </div>
            )}
        </div>
    );
};

export default OKRCard;

