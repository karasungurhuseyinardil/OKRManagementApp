/**
 * OKR Card Component
 * 
 * Displays an individual OKR objective with its key results
 * Supports inline progress editing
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
    Weight
} from 'lucide-react';
import ProgressBar from './ProgressBar';
import './OKRCard.css';

const OKRCard = ({
    objective,
    onEdit,
    onDelete,
    onProgressUpdate,
    onKeyResultProgressUpdate,
    onWeightUpdate,
    showActions = true,
    expandable = true,
    canEditProgress = true
}) => {
    const [isExpanded, setIsExpanded] = useState(false);
    const [editingProgress, setEditingProgress] = useState(false);
    const [editingKRProgress, setEditingKRProgress] = useState(null);
    const [editingWeight, setEditingWeight] = useState(false);
    const [tempProgress, setTempProgress] = useState(objective.progress || 0);
    const [tempKRProgress, setTempKRProgress] = useState(0);
    const [tempWeight, setTempWeight] = useState(objective.weight || 0);
    const [saving, setSaving] = useState(false);

    const formatDate = (dateString) => {
        if (!dateString) return 'N/A';
        return new Date(dateString).toLocaleDateString('en-US', {
            year: 'numeric',
            month: 'short',
            day: 'numeric'
        });
    };

    const getStatusBadge = (statusId) => {
        const statuses = {
            1: { label: 'In Progress', class: 'badge-success' },
            2: { label: 'Completed', class: 'badge-warning' },
            3: { label: 'Cancelled', class: 'badge-danger' },
            default: { label: 'Not Started', class: 'badge-primary' }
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
                await onProgressUpdate(objective.id, tempProgress);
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
        setEditingKRProgress(kr.id);
    };

    const handleKRProgressSave = async (krId) => {
        if (onKeyResultProgressUpdate) {
            setSaving(true);
            try {
                await onKeyResultProgressUpdate(krId, tempKRProgress);
                setEditingKRProgress(null);
            } catch (err) {
                console.error('Error updating key result progress:', err);
            } finally {
                setSaving(false);
            }
        } else {
            setEditingKRProgress(null);
        }
    };

    const handleKRProgressCancel = () => {
        setTempKRProgress(0);
        setEditingKRProgress(null);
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
                await onWeightUpdate(objective.id, tempWeight);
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
                                        title="Save"
                                    >
                                        <Check size={12} />
                                    </button>
                                    <button
                                        className="btn btn-xs btn-ghost weight-action-btn"
                                        onClick={handleWeightCancel}
                                        disabled={saving}
                                        title="Cancel"
                                    >
                                        <X size={12} />
                                    </button>
                                </span>
                            ) : (
                                <span
                                    className={`okr-meta-item ${onWeightUpdate ? 'weight-editable' : ''}`}
                                    onClick={onWeightUpdate ? handleWeightEdit : undefined}
                                    title={onWeightUpdate ? 'Click to edit weight' : ''}
                                >
                                    <TrendingUp size={14} />
                                    Weight: {objective.weight}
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
                                    title="Edit"
                                >
                                    <Edit2 size={16} />
                                </button>
                            )}
                            {onDelete && (
                                <button
                                    className="btn btn-ghost btn-icon btn-sm"
                                    onClick={() => onDelete(objective.id)}
                                    title="Delete"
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
                                title="Save"
                            >
                                <Check size={14} />
                            </button>
                            <button
                                className="btn btn-sm btn-ghost"
                                onClick={handleProgressCancel}
                                disabled={saving}
                                title="Cancel"
                            >
                                <X size={14} />
                            </button>
                        </div>
                    </div>
                ) : (
                    <div
                        className={`progress-display ${canEditProgress && onProgressUpdate ? 'editable' : ''}`}
                        onClick={() => canEditProgress && onProgressUpdate && handleProgressEdit()}
                        title={canEditProgress && onProgressUpdate ? 'Click to edit progress' : ''}
                    >
                        <ProgressBar
                            value={objective.progress || 0}
                            size="md"
                        />
                        {canEditProgress && onProgressUpdate && (
                            <span className="edit-hint">
                                <Edit2 size={12} />
                            </span>
                        )}
                    </div>
                )}
            </div>

            {/* Key Results Section */}
            {expandable && isExpanded && objective.keyResults?.length > 0 && (
                <div className="key-results-section">
                    <h5 className="key-results-title">Key Results</h5>
                    <div className="key-results-list">
                        {objective.keyResults.map((kr) => (
                            <div key={kr.id} className="key-result-item">
                                <div className="kr-info">
                                    <span className="kr-title">{kr.title}</span>
                                    <span className="kr-date">
                                        Target: {formatDate(kr.targetDate)}
                                    </span>
                                </div>
                                <div className="kr-progress">
                                    {editingKRProgress === kr.id ? (
                                        <div className="kr-progress-edit">
                                            <input
                                                type="range"
                                                min="0"
                                                max="100"
                                                value={tempKRProgress}
                                                onChange={(e) => setTempKRProgress(parseInt(e.target.value))}
                                                className="progress-slider-sm"
                                            />
                                            <span className="kr-progress-value">{tempKRProgress}%</span>
                                            <button
                                                className="btn btn-xs btn-success"
                                                onClick={() => handleKRProgressSave(kr.id)}
                                                disabled={saving}
                                            >
                                                <Check size={12} />
                                            </button>
                                            <button
                                                className="btn btn-xs btn-ghost"
                                                onClick={handleKRProgressCancel}
                                                disabled={saving}
                                            >
                                                <X size={12} />
                                            </button>
                                        </div>
                                    ) : (
                                        <div
                                            className={`kr-progress-display ${canEditProgress && onKeyResultProgressUpdate ? 'editable' : ''}`}
                                            onClick={() => canEditProgress && onKeyResultProgressUpdate && handleKRProgressEdit(kr)}
                                            title={canEditProgress && onKeyResultProgressUpdate ? 'Click to edit progress' : ''}
                                        >
                                            <ProgressBar
                                                value={kr.progress || 0}
                                                size="sm"
                                            />
                                            {canEditProgress && onKeyResultProgressUpdate && (
                                                <span className="edit-hint-sm">
                                                    <Edit2 size={10} />
                                                </span>
                                            )}
                                        </div>
                                    )}
                                </div>
                            </div>
                        ))}
                    </div>
                </div>
            )}
        </div>
    );
};

export default OKRCard;

