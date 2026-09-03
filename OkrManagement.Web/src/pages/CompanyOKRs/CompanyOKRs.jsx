/**
 * Company OKRs Page
 * 
 * Displays all company-level objectives and their key results
 */

import { useState, useEffect, useCallback } from 'react';
import { useAuth } from '../../context/useAuth';
import { usePeriod } from '../../context/usePeriod';
import { companyObjectiveService } from '../../services';
import OKRCard from '../../components/OKR/OKRCard';
import ProgressBar from '../../components/OKR/ProgressBar';
import {
    Building2,
    Plus,
    RefreshCw,
    AlertCircle,
    TrendingUp,
    Target,
    X,
    Edit2,
    Check,
    Trash2
} from 'lucide-react';
import './CompanyOKRs.css';

const CompanyOKRs = () => {
    const { hasPermission } = useAuth();
    const { selectedPeriodId } = usePeriod();

    // Yetki kontrolleri, rol adına değil izin matrisine bakar: API de aynı
    // CompanyOKRs modülüne bakıyor. Seed'de bu izinler yalnızca Admin'de.
    const canAdd = hasPermission('CompanyOKRs.Add');
    const canEdit = hasPermission('CompanyOKRs.Edit');
    const canDelete = hasPermission('CompanyOKRs.Delete');

    const [objectives, setObjectives] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState(null);
    const [selectedObjective, setSelectedObjective] = useState(null);
    const [isModalOpen, setIsModalOpen] = useState(false);
    const [isAddModalOpen, setIsAddModalOpen] = useState(false);
    const [newObjective, setNewObjective] = useState({ title: '', weight: 10 });
    const [submitting, setSubmitting] = useState(false);
    const [editingProgressId, setEditingProgressId] = useState(null);
    const [tempProgress, setTempProgress] = useState(0);

    const fetchObjectives = useCallback(async () => {
        setLoading(true);
        setError(null);

        try {
            const data = await companyObjectiveService.getAll(selectedPeriodId);
            setObjectives(Array.isArray(data) ? data : []);
        } catch (err) {
            console.error('Error fetching company objectives:', err);
            setError('Failed to load company objectives. Please try again.');
        } finally {
            setLoading(false);
        }
    }, [selectedPeriodId]);

    // fetchObjectives changes with the selected period, so switching it in the
    // header re-reads the page.
    useEffect(() => {
        fetchObjectives();
    }, [fetchObjectives]);

    const fetchObjectiveDetails = async (id) => {
        try {
            const data = await companyObjectiveService.getById(id);
            setSelectedObjective(data);
            setIsModalOpen(true);
        } catch (err) {
            console.error('Error fetching objective details:', err);
            setError('Failed to load objective details.');
        }
    };

    const handleAddObjective = async (e) => {
        e.preventDefault();
        setSubmitting(true);

        try {
            // A new objective belongs to the period being viewed, not always
            // the current one, so it does not vanish the moment it is created.
            await companyObjectiveService.create({ ...newObjective, periodId: selectedPeriodId });
            setNewObjective({ title: '', weight: 10 });
            setIsAddModalOpen(false);
            await fetchObjectives();
        } catch (err) {
            console.error('Error creating objective:', err);
            setError('Failed to create objective. Please try again.');
        } finally {
            setSubmitting(false);
        }
    };

    const handleDeleteObjective = async (id) => {
        if (!window.confirm('Are you sure you want to delete this objective?')) return;

        try {
            await companyObjectiveService.delete(id);
            await fetchObjectives();
        } catch (err) {
            console.error('Error deleting objective:', err);
            setError('Failed to delete objective. Please try again.');
        }
    };

    const handleProgressEdit = (objective) => {
        setEditingProgressId(objective.id);
        setTempProgress(objective.progress || 0);
    };

    const handleProgressSave = async (id) => {
        try {
            await companyObjectiveService.updateProgress(id, tempProgress);
            await fetchObjectives();
            setEditingProgressId(null);
        } catch (err) {
            console.error('Error updating progress:', err);
            setError('Failed to update progress. Please try again.');
        }
    };

    // Ağırlıklı ortalama hesapla
    // Formül: Σ(Ağırlık × İlerleme) / Σ(Ağırlık)
    const calculateWeightedProgress = () => {
        if (objectives.length === 0) return 0;

        const totalWeight = objectives.reduce((acc, obj) => acc + (obj.weight || 0), 0);
        if (totalWeight === 0) return 0;

        const weightedSum = objectives.reduce((acc, obj) => {
            return acc + ((obj.weight || 0) * (obj.progress || 0));
        }, 0);

        return Math.round(weightedSum / totalWeight);
    };


    if (loading) {
        return (
            <div className="loader-container">
                <div className="loader"></div>
            </div>
        );
    }

    return (
        <div className="company-okrs-page animate-fadeIn">
            {/* Page Header */}
            <div className="page-header">
                <div className="page-title-row">
                    <h1 className="page-title">
                        <Building2 size={32} className="title-icon" />
                        Company OKRs
                    </h1>
                    <div className="header-actions">
                        <button
                            className="btn btn-secondary"
                            onClick={fetchObjectives}
                        >
                            <RefreshCw size={18} />
                            Refresh
                        </button>
                        {canAdd && (
                            <button
                                className="btn btn-primary"
                                onClick={() => setIsAddModalOpen(true)}
                            >
                                <Plus size={18} />
                                Add Objective
                            </button>
                        )}
                    </div>
                </div>
                <p className="page-subtitle">
                    Manage and track company-wide objectives and key results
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

            {/* Stats Summary */}
            <div className="okr-stats-bar">
                <div className="stat-item">
                    <Target size={20} />
                    <span className="stat-value">{objectives.length}</span>
                    <span className="stat-label">Objectives</span>
                </div>
                <div className="stat-divider"></div>
                <div className="stat-item">
                    <TrendingUp size={20} />
                    <span className="stat-value">{calculateWeightedProgress()}%</span>
                    <span className="stat-label">Avg Progress</span>
                </div>
                <div className="stat-divider"></div>
                <div className="stat-item progress-stat">
                    <span className="stat-label">Overall Progress</span>
                    <div className="stat-progress">
                        <ProgressBar value={calculateWeightedProgress()} size="sm" />
                    </div>
                </div>
            </div>

            {/* Objectives List */}
            <div className="objectives-grid">
                {objectives.length > 0 ? (
                    objectives.map((objective) => (
                        <div
                            key={objective.id}
                            className="objective-card card"
                            onClick={() => fetchObjectiveDetails(objective.id)}
                        >
                            <div className="objective-card-header">
                                <div className="objective-icon">
                                    <Target size={24} />
                                </div>
                                <div className="objective-info">
                                    <h3 className="objective-title">{objective.title}</h3>
                                    <div className="objective-meta">
                                        <span className="meta-item">Weight: {objective.weight}</span>
                                        <span className="meta-item">Total: {objective.totalWeight || 0}</span>
                                    </div>
                                </div>
                                {/* Admin aksiyonları */}
                                {canDelete && (
                                    <div className="card-actions" onClick={(e) => e.stopPropagation()}>
                                        <button
                                            className="btn btn-ghost btn-icon btn-sm"
                                            onClick={() => handleDeleteObjective(objective.id)}
                                            title="Delete"
                                        >
                                            <Trash2 size={16} />
                                        </button>
                                    </div>
                                )}
                            </div>
                            <div className="objective-progress">
                                {editingProgressId === objective.id ? (
                                    <div className="progress-edit-inline" onClick={(e) => e.stopPropagation()}>
                                        <input
                                            type="range"
                                            min="0"
                                            max="100"
                                            value={tempProgress}
                                            onChange={(e) => setTempProgress(parseInt(e.target.value))}
                                            className="progress-slider"
                                        />
                                        <span className="progress-value">{tempProgress}%</span>
                                        <button
                                            className="btn btn-xs btn-success"
                                            onClick={() => handleProgressSave(objective.id)}
                                        >
                                            <Check size={14} />
                                        </button>
                                        <button
                                            className="btn btn-xs btn-ghost"
                                            onClick={() => setEditingProgressId(null)}
                                        >
                                            <X size={14} />
                                        </button>
                                    </div>
                                ) : (
                                    <div className={`progress-wrapper ${canEdit && !objective.isProgressDerived ? 'editable' : ''}`}>
                                        <ProgressBar value={objective.progress || 0} size="md" />
                                        {objective.isProgressDerived && (
                                            <span className="derived-hint">from department OKRs</span>
                                        )}
                                        {canEdit && !objective.isProgressDerived && (
                                            <button
                                                className="edit-progress-btn"
                                                onClick={(e) => {
                                                    e.stopPropagation();
                                                    handleProgressEdit(objective);
                                                }}
                                                title="Edit progress"
                                            >
                                                <Edit2 size={14} />
                                            </button>
                                        )}
                                    </div>
                                )}
                            </div>
                        </div>
                    ))
                ) : (
                    <div className="empty-state">
                        <Building2 size={64} />
                        <h3>No Company OKRs Found</h3>
                        <p>Get started by creating your first company objective</p>
                        {canAdd && (
                            <button
                                className="btn btn-primary"
                                onClick={() => setIsAddModalOpen(true)}
                            >
                                <Plus size={18} />
                                Add Objective
                            </button>
                        )}
                    </div>
                )}
            </div>

            {/* Detail Modal */}
            {isModalOpen && selectedObjective && (
                <div className="modal-overlay" onClick={() => setIsModalOpen(false)}>
                    <div className="modal-content" onClick={(e) => e.stopPropagation()}>
                        <div className="modal-header">
                            <h2>{selectedObjective.title}</h2>
                            <button
                                className="btn btn-ghost btn-icon"
                                onClick={() => setIsModalOpen(false)}
                            >
                                <X size={20} />
                            </button>
                        </div>
                        <div className="modal-body">
                            <div className="detail-stats">
                                <div className="detail-stat">
                                    <span className="detail-label">Weight</span>
                                    <span className="detail-value">{selectedObjective.weight}</span>
                                </div>
                                <div className="detail-stat">
                                    <span className="detail-label">Progress</span>
                                    <span className="detail-value">{selectedObjective.progress || 0}%</span>
                                </div>
                                <div className="detail-stat">
                                    <span className="detail-label">Created</span>
                                    <span className="detail-value">
                                        {new Date(selectedObjective.createdDate).toLocaleDateString()}
                                    </span>
                                </div>
                            </div>

                            <div className="detail-progress">
                                <ProgressBar value={selectedObjective.progress || 0} size="lg" />
                            </div>

                            {selectedObjective.okrObjectives?.length > 0 && (
                                <div className="linked-okrs">
                                    <h4>Linked OKR Objectives</h4>
                                    <div className="linked-okrs-list">
                                        {selectedObjective.okrObjectives.map((okr) => (
                                            <OKRCard
                                                key={okr.id}
                                                objective={okr}
                                                showActions={false}
                                                expandable={true}
                                            />
                                        ))}
                                    </div>
                                </div>
                            )}
                        </div>
                    </div>
                </div>
            )}

            {/* Add Modal */}
            {isAddModalOpen && (
                <div className="modal-overlay" onClick={() => setIsAddModalOpen(false)}>
                    <div className="modal-content modal-sm" onClick={(e) => e.stopPropagation()}>
                        <div className="modal-header">
                            <h2>Add Company Objective</h2>
                            <button
                                className="btn btn-ghost btn-icon"
                                onClick={() => setIsAddModalOpen(false)}
                            >
                                <X size={20} />
                            </button>
                        </div>
                        <form onSubmit={handleAddObjective}>
                            <div className="modal-body">
                                <div className="form-group">
                                    <label className="form-label">Title</label>
                                    <input
                                        type="text"
                                        className="form-input"
                                        placeholder="Enter objective title"
                                        value={newObjective.title}
                                        onChange={(e) => setNewObjective({ ...newObjective, title: e.target.value })}
                                        required
                                    />
                                </div>
                                <div className="form-group">
                                    <label className="form-label">Weight</label>
                                    <input
                                        type="number"
                                        className="form-input"
                                        placeholder="Enter weight"
                                        value={newObjective.weight}
                                        onChange={(e) => setNewObjective({ ...newObjective, weight: parseInt(e.target.value) || 0 })}
                                        min="1"
                                        max="100"
                                        required
                                    />
                                </div>
                            </div>
                            <div className="modal-footer">
                                <button
                                    type="button"
                                    className="btn btn-secondary"
                                    onClick={() => setIsAddModalOpen(false)}
                                >
                                    Cancel
                                </button>
                                <button
                                    type="submit"
                                    className="btn btn-primary"
                                    disabled={submitting}
                                >
                                    {submitting ? 'Creating...' : 'Create Objective'}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}
        </div>
    );
};

export default CompanyOKRs;
