/**
 * User OKRs Page (My OKRs)
 * 
 * Displays the current user's personal objectives and key results
 */

import { useState, useEffect, useCallback } from 'react';
import { useAuth } from '../../context/useAuth';
import { usePeriod } from '../../context/usePeriod';
import { okrObjectiveService, keyResultService, keyResultTransactionService, companyObjectiveService } from '../../services';
import OKRCard from '../../components/OKR/OKRCard';
import KeyResultEditModal from '../../components/OKR/KeyResultEditModal';
import ProgressBar from '../../components/OKR/ProgressBar';
import {
    User,
    Plus,
    RefreshCw,
    AlertCircle,
    Target,
    TrendingUp,
    Award,
    X,
    Calendar,
    CalendarArrowUp,
    Building2
} from 'lucide-react';
import './UserOKRs.css';

// The API's OkrStatus. A cancelled objective keeps its figure but counts
// towards nothing: not this page's average, not a company objective above it.
const STATUS_IN_PROGRESS = 1;
const STATUS_CANCELLED = 3;
const STATUS_OPTIONS = [
    { id: STATUS_IN_PROGRESS, label: 'In Progress' },
    { id: 2, label: 'Completed' },
    { id: STATUS_CANCELLED, label: 'Cancelled' }
];

const UserOKRs = () => {
    const { getUserId, hasPermission } = useAuth();
    const { periods, selectedPeriod, selectedPeriodId, selectPeriod } = usePeriod();

    // A closed period is read-only. The API refuses the writes either way;
    // this keeps the page from offering them.
    const periodIsClosed = selectedPeriod?.isClosed === true;

    // Filing a department objective and moving one to another company objective
    // are TeamOKRs actions. Filing one also needs a department manager, which
    // the API checks and explains.
    const canFileDepartmentObjectives = hasPermission('TeamOKRs.Add');
    const canLinkDepartmentObjectives = hasPermission('TeamOKRs.Edit');
    const needsCompanyObjectives = canFileDepartmentObjectives || canLinkDepartmentObjectives;

    // The company objectives of the selected period - the only ones a
    // department objective in it can count towards. Kept with the period they
    // were read for, so a switch never offers the previous period's.
    const [loadedCompanyObjectives, setLoadedCompanyObjectives] = useState({ periodId: null, items: [] });
    const companyObjectives = loadedCompanyObjectives.periodId === selectedPeriodId
        ? loadedCompanyObjectives.items
        : [];
    const [linkingObjective, setLinkingObjective] = useState(null);
    const [linkTargetId, setLinkTargetId] = useState('');

    // Renaming an objective and moving its status
    const [editingObjective, setEditingObjective] = useState(null);
    const [editForm, setEditForm] = useState({ title: '', statusId: STATUS_IN_PROGRESS, note: '' });

    // The key result whose title and target date are being changed
    const [editingKeyResult, setEditingKeyResult] = useState(null);
    const [objectives, setObjectives] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState(null);
    const [isAddModalOpen, setIsAddModalOpen] = useState(false);
    const [isAddKRModalOpen, setIsAddKRModalOpen] = useState(false);
    const [selectedObjectiveId, setSelectedObjectiveId] = useState(null);
    const [newObjective, setNewObjective] = useState({ title: '', weight: 10, companyObjectiveId: '' });
    const [newKeyResult, setNewKeyResult] = useState({ title: '', targetDate: '', weight: 1 });
    const [submitting, setSubmitting] = useState(false);

    // Carrying work into the next cycle
    const [isCarryOverModalOpen, setIsCarryOverModalOpen] = useState(false);
    const [carryOverTargetId, setCarryOverTargetId] = useState('');
    const [carryingOver, setCarryingOver] = useState(false);
    const [carryOverSummary, setCarryOverSummary] = useState(null);

    const fetchObjectives = useCallback(async () => {
        setLoading(true);
        setError(null);

        try {
            const userId = getUserId();
            if (userId) {
                const data = await okrObjectiveService.getByUserId(userId, selectedPeriodId);
                setObjectives(Array.isArray(data) ? data : []);
            }
        } catch (err) {
            console.error('Error fetching objectives:', err);
            setError('Failed to load your objectives. Please try again.');
        } finally {
            setLoading(false);
        }
    }, [getUserId, selectedPeriodId]);

    // After a change made on this page: re-read without the full-page loader.
    // The loader replaces the list, which unmounts every card and closes any
    // that were open - including the one just edited.
    const refreshObjectives = useCallback(async () => {
        try {
            const userId = getUserId();
            if (userId) {
                const data = await okrObjectiveService.getByUserId(userId, selectedPeriodId);
                setObjectives(Array.isArray(data) ? data : []);
            }
        } catch (err) {
            console.error('Error refreshing objectives:', err);
            setError('Failed to reload your objectives. Please try again.');
        }
    }, [getUserId, selectedPeriodId]);

    // fetchObjectives changes with the selected period, so switching it in the
    // header re-reads the page.
    useEffect(() => {
        fetchObjectives();
    }, [fetchObjectives]);

    useEffect(() => {
        // Without a period the list would span every cycle, and a link across
        // cycles is refused anyway.
        if (!needsCompanyObjectives || !selectedPeriodId) return;

        let cancelled = false;

        companyObjectiveService.getAll(selectedPeriodId)
            .then((data) => {
                if (!cancelled) {
                    setLoadedCompanyObjectives({ periodId: selectedPeriodId, items: Array.isArray(data) ? data : [] });
                }
            })
            .catch((err) => {
                // Only the linking controls depend on this; the page still works.
                console.error('Error fetching company objectives:', err);
            });

        return () => {
            cancelled = true;
        };
    }, [needsCompanyObjectives, selectedPeriodId]);

    const handleAddObjective = async (e) => {
        e.preventDefault();
        setSubmitting(true);

        try {
            const objective = {
                title: newObjective.title,
                weight: newObjective.weight,
                createdByUserId: getUserId(),
                periodId: selectedPeriodId
            };

            // Tied to a company objective it is a department objective, filed
            // through the endpoint for those.
            if (newObjective.companyObjectiveId) {
                await okrObjectiveService.createDepartmentObjective({
                    ...objective,
                    companyObjectiveId: Number(newObjective.companyObjectiveId)
                });
            } else {
                await okrObjectiveService.create(objective);
            }

            setNewObjective({ title: '', weight: 10, companyObjectiveId: '' });
            setIsAddModalOpen(false);
            await refreshObjectives();
        } catch (err) {
            console.error('Error creating objective:', err);
            setError(err.response?.data?.message || 'Failed to create objective. Please try again.');
        } finally {
            setSubmitting(false);
        }
    };

    const handleAddKeyResult = async (e) => {
        e.preventDefault();
        setSubmitting(true);

        try {
            const userId = getUserId();
            await keyResultService.create({
                ...newKeyResult,
                createdByUserId: userId,
                okrObjectiveId: selectedObjectiveId
            });
            setNewKeyResult({ title: '', targetDate: '', weight: 1 });
            setIsAddKRModalOpen(false);
            await refreshObjectives();
        } catch (err) {
            console.error('Error creating key result:', err);
            setError('Failed to create key result. Please try again.');
        } finally {
            setSubmitting(false);
        }
    };

    const handleDeleteObjective = async (id) => {
        if (!window.confirm('Are you sure you want to delete this objective?')) return;

        try {
            await okrObjectiveService.delete(id);
            await refreshObjectives();
        } catch (err) {
            console.error('Error deleting objective:', err);
            setError('Failed to delete objective. Please try again.');
        }
    };

    const handleProgressUpdate = async (objectiveId, newProgress) => {
        try {
            await okrObjectiveService.updateProgress(objectiveId, newProgress);
            await refreshObjectives();
        } catch (err) {
            console.error('Error updating progress:', err);
            setError('Failed to update progress. Please try again.');
        }
    };

    const handleKeyResultProgressUpdate = async (keyResultId, newProgress, previousProgress = 0) => {
        try {
            await keyResultService.updateProgress(keyResultId, newProgress);

            // Progress moves are the check-in history; record one so the panel has
            // something to show. A failure here must not fail the progress update.
            try {
                await keyResultTransactionService.create({
                    keyResultId,
                    content: `Progress updated from ${previousProgress}% to ${newProgress}%.`,
                    startingRate: previousProgress,
                    endingRate: newProgress
                });
            } catch (historyErr) {
                console.error('Error recording key result check-in:', historyErr);
            }

            await refreshObjectives();
        } catch (err) {
            console.error('Error updating key result progress:', err);
            setError('Failed to update Key Result progress. Please try again.');
        }
    };

    const handleKeyResultWeightUpdate = async (keyResultId, weight) => {
        try {
            await keyResultService.update(keyResultId, { weight });
            await refreshObjectives();
        } catch (err) {
            console.error('Error updating key result weight:', err);
            setError('Failed to update the Key Result weight. Please try again.');
        }
    };

    const handleWeightUpdate = async (objectiveId, newWeight) => {
        try {
            await okrObjectiveService.updateWeight(objectiveId, newWeight);
            await refreshObjectives();
        } catch (err) {
            console.error('Error updating weight:', err);
            setError('Failed to update weight. Please try again.');
        }
    };

    const openAddKRModal = (objectiveId) => {
        setSelectedObjectiveId(objectiveId);
        setIsAddKRModalOpen(true);
    };

    const openLinkModal = (objective) => {
        setLinkingObjective(objective);
        setLinkTargetId(objective.companyObjectiveId ? String(objective.companyObjectiveId) : '');
    };

    const handleLinkCompanyObjective = async (e) => {
        e.preventDefault();
        if (!linkingObjective || !linkTargetId) return;

        setSubmitting(true);
        setError(null);

        try {
            // The department endpoint replaces the whole objective, so what is
            // not changing goes back as it is.
            await okrObjectiveService.updateDepartmentObjective(linkingObjective.id, {
                title: linkingObjective.title,
                weight: linkingObjective.weight,
                statusId: linkingObjective.statusId || 1,
                companyObjectiveId: Number(linkTargetId)
            });
            setLinkingObjective(null);
            await refreshObjectives();
        } catch (err) {
            console.error('Error linking objective to a company objective:', err);
            setError(err.response?.data?.message || 'Failed to link the objective. Please try again.');
            setLinkingObjective(null);
        } finally {
            setSubmitting(false);
        }
    };

    const handleDeleteKeyResult = async (keyResult) => {
        // Deleting one that was handed out leaves the takers' objectives alone;
        // they just stop feeding it.
        const note = keyResult.isProgressDerived
            ? '\n\nThe people it was assigned to keep their objectives.'
            : '';
        if (!window.confirm(`Delete "${keyResult.title}"?${note}`)) return;

        try {
            await keyResultService.delete(keyResult.id);
            await refreshObjectives();
        } catch (err) {
            console.error('Error deleting key result:', err);
            setError(err.response?.data?.message || 'Failed to delete the Key Result. Please try again.');
        }
    };

    const openEditModal = (objective) => {
        setEditingObjective(objective);
        setEditForm({
            title: objective.title,
            statusId: objective.statusId || STATUS_IN_PROGRESS,
            note: ''
        });
    };

    const editChangesStatus = editingObjective !== null &&
        Number(editForm.statusId) !== (editingObjective.statusId || STATUS_IN_PROGRESS);

    const handleSaveObjective = async (e) => {
        e.preventDefault();
        if (!editingObjective) return;

        setSubmitting(true);
        setError(null);

        try {
            const title = editForm.title.trim();
            if (title && title !== editingObjective.title) {
                await okrObjectiveService.update(editingObjective.id, { title });
            }

            // A status goes through the objective's history, which keeps who
            // changed it and why.
            if (editChangesStatus) {
                const statusId = Number(editForm.statusId);
                const label = STATUS_OPTIONS.find((s) => s.id === statusId)?.label;

                await okrObjectiveService.changeStatus(editingObjective.id, {
                    statusId,
                    content: editForm.note.trim() || `Status changed to ${label}.`
                });
            }

            setEditingObjective(null);
            await refreshObjectives();
        } catch (err) {
            console.error('Error saving objective:', err);
            setError(err.response?.data?.message || 'Failed to save the objective. Please try again.');
            setEditingObjective(null);
        } finally {
            setSubmitting(false);
        }
    };

    // Calculate stats
    const calculateStats = () => {
        const total = objectives.length;

        // Ağırlıklı ortalama hesapla - vazgeçilen hedefler sayılmaz
        const counted = objectives.filter((obj) => obj.statusId !== STATUS_CANCELLED);
        const totalWeight = counted.reduce((acc, obj) => acc + (obj.weight || 0), 0);
        const avgProgress = totalWeight > 0
            ? Math.round(counted.reduce((acc, obj) => acc + ((obj.progress || 0) * (obj.weight || 0)), 0) / totalWeight)
            : 0;

        const completed = objectives.filter(obj => (obj.progress || 0) >= 100).length;
        const totalKeyResults = objectives.reduce((acc, obj) => acc + (obj.keyResults?.length || 0), 0);

        return { total, avgProgress, completed, totalKeyResults };
    };

    const openCarryOverModal = () => {
        // Default to the next cycle by start date, which is what "carry over"
        // usually means; anything else is one click away.
        const source = periods.find((p) => p.id === selectedPeriodId);

        const next = periods
            .filter((p) => p.id !== selectedPeriodId && (!source || new Date(p.startDate) > new Date(source.startDate)))
            .sort((a, b) => new Date(a.startDate) - new Date(b.startDate))[0];

        setCarryOverTargetId(next?.id ?? '');
        setCarryOverSummary(null);
        setIsCarryOverModalOpen(true);
    };

    const handleCarryOver = async (e) => {
        e.preventDefault();
        if (!carryOverTargetId) return;

        setCarryingOver(true);
        setError(null);

        try {
            const summary = await okrObjectiveService.carryOver({
                fromPeriodId: selectedPeriodId,
                toPeriodId: Number(carryOverTargetId)
            });

            setCarryOverSummary(summary);

            // Follow the work: the copies are in the other cycle, not this one.
            if (summary.copiedObjectiveCount > 0) {
                selectPeriod(Number(carryOverTargetId));
                setIsCarryOverModalOpen(false);
            }
        } catch (err) {
            console.error('Error carrying objectives over:', err);
            setError(err.response?.data?.message || 'Failed to carry the objectives over. Please try again.');
        } finally {
            setCarryingOver(false);
        }
    };

    const stats = calculateStats();

    if (loading) {
        return (
            <div className="loader-container">
                <div className="loader"></div>
            </div>
        );
    }

    return (
        <div className="user-okrs-page animate-fadeIn">
            {/* Page Header */}
            <div className="page-header">
                <div className="page-title-row">
                    <h1 className="page-title">
                        <User size={32} className="title-icon" />
                        My OKRs
                    </h1>
                    <div className="header-actions">
                        <button
                            className="btn btn-secondary"
                            onClick={fetchObjectives}
                        >
                            <RefreshCw size={18} />
                            Refresh
                        </button>
                        {periods.length > 1 && (
                            <button
                                className="btn btn-secondary"
                                onClick={openCarryOverModal}
                                title="Copy what is unfinished into another period"
                            >
                                <CalendarArrowUp size={18} />
                                Carry Over
                            </button>
                        )}
                        {!periodIsClosed && (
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
                    {periodIsClosed
                        ? `${selectedPeriod?.name} is closed - these objectives are read-only`
                        : 'Track and manage your personal objectives and key results'}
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

            {/* Stats Cards */}
            <div className="user-stats-grid">
                <div className="stat-card card">
                    <div className="stat-icon">
                        <Target size={24} />
                    </div>
                    <div className="stat-content">
                        <span className="stat-value">{stats.total}</span>
                        <span className="stat-label">Objectives</span>
                    </div>
                </div>

                <div className="stat-card card">
                    <div className="stat-icon success">
                        <TrendingUp size={24} />
                    </div>
                    <div className="stat-content">
                        <span className="stat-value">{stats.avgProgress}%</span>
                        <span className="stat-label">Avg Progress</span>
                    </div>
                </div>

                <div className="stat-card card">
                    <div className="stat-icon warning">
                        <Award size={24} />
                    </div>
                    <div className="stat-content">
                        <span className="stat-value">{stats.completed}</span>
                        <span className="stat-label">Completed</span>
                    </div>
                </div>

                <div className="stat-card card">
                    <div className="stat-icon danger">
                        <Calendar size={24} />
                    </div>
                    <div className="stat-content">
                        <span className="stat-value">{stats.totalKeyResults}</span>
                        <span className="stat-label">Key Results</span>
                    </div>
                </div>
            </div>

            {/* Overall Progress */}
            <div className="overall-progress card">
                <div className="progress-header">
                    <span>Overall Progress</span>
                    <span className="progress-value">{stats.avgProgress}%</span>
                </div>
                <ProgressBar value={stats.avgProgress} size="lg" />
            </div>

            {/* Objectives List */}
            <div className="objectives-section">
                <div className="section-header">
                    <h3>Your Objectives</h3>
                    <span className="section-count">{objectives.length} objectives</span>
                </div>

                {objectives.length > 0 ? (
                    <div className="objectives-list">
                        {objectives.map((objective) => (
                            <div key={objective.id} className="objective-wrapper">
                                <OKRCard
                                    objective={objective}
                                    showActions={!periodIsClosed}
                                    expandable={true}
                                    canEditProgress={!periodIsClosed}
                                    onEdit={periodIsClosed ? undefined : openEditModal}
                                    onDelete={periodIsClosed ? undefined : handleDeleteObjective}
                                    onProgressUpdate={periodIsClosed ? undefined : handleProgressUpdate}
                                    onKeyResultProgressUpdate={periodIsClosed ? undefined : handleKeyResultProgressUpdate}
                                    onKeyResultWeightUpdate={periodIsClosed ? undefined : handleKeyResultWeightUpdate}
                                    onKeyResultEdit={periodIsClosed ? undefined : setEditingKeyResult}
                                    onKeyResultDelete={periodIsClosed ? undefined : handleDeleteKeyResult}
                                    onWeightUpdate={periodIsClosed ? undefined : handleWeightUpdate}
                                />
                                {!periodIsClosed && (
                                    <div className="objective-actions">
                                        {canLinkDepartmentObjectives && companyObjectives.length > 0 && (
                                            <button
                                                className="btn btn-secondary btn-sm"
                                                onClick={() => openLinkModal(objective)}
                                                title="Choose the company objective this counts towards"
                                            >
                                                <Building2 size={16} />
                                                {objective.companyObjectiveId ? 'Change Company Objective' : 'Link to Company Objective'}
                                            </button>
                                        )}
                                        <button
                                            className="btn btn-secondary btn-sm"
                                            onClick={() => openAddKRModal(objective.id)}
                                        >
                                            <Plus size={16} />
                                            Add Key Result
                                        </button>
                                    </div>
                                )}
                            </div>
                        ))}
                    </div>
                ) : (
                    <div className="empty-state card">
                        <Target size={64} />
                        <h3>No Objectives Yet</h3>
                        <p>
                            {periodIsClosed
                                ? 'This period is closed, so nothing can be added to it'
                                : 'Start by creating your first personal objective'}
                        </p>
                        {!periodIsClosed && (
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

            {/* Carry Over Modal */}
            {isCarryOverModalOpen && (
                <div className="modal-overlay" onClick={() => setIsCarryOverModalOpen(false)}>
                    <div className="modal-content modal-sm" onClick={(e) => e.stopPropagation()}>
                        <div className="modal-header">
                            <h2>Carry Over</h2>
                            <button
                                className="btn btn-ghost btn-icon"
                                onClick={() => setIsCarryOverModalOpen(false)}
                            >
                                <X size={20} />
                            </button>
                        </div>
                        <form onSubmit={handleCarryOver}>
                            <div className="modal-body">
                                <p className="form-hint">
                                    Copies the objectives you have not finished in{' '}
                                    <strong>{periods.find((p) => p.id === selectedPeriodId)?.name}</strong>,
                                    with their key results, into the period you pick. Progress starts
                                    over and this period is left exactly as it is. A department
                                    objective reattaches itself to the company objective of the same
                                    name in that period, so have those carried over first.
                                </p>
                                <div className="form-group">
                                    <label className="form-label">Copy into</label>
                                    <select
                                        className="form-input"
                                        value={carryOverTargetId}
                                        onChange={(e) => setCarryOverTargetId(e.target.value)}
                                        required
                                    >
                                        <option value="">Select a period</option>
                                        {periods
                                            .filter((p) => p.id !== selectedPeriodId)
                                            .map((period) => (
                                                <option key={period.id} value={period.id}>
                                                    {period.name}{period.isCurrent ? ' (current)' : ''}
                                                </option>
                                            ))}
                                    </select>
                                </div>
                                {carryOverSummary && carryOverSummary.copiedObjectiveCount === 0 && (
                                    <p className="form-hint">
                                        Nothing to copy: {carryOverSummary.skippedObjectiveCount} objective(s)
                                        here are either finished or already in that period.
                                    </p>
                                )}
                            </div>
                            <div className="modal-footer">
                                <button
                                    type="button"
                                    className="btn btn-secondary"
                                    onClick={() => setIsCarryOverModalOpen(false)}
                                >
                                    Cancel
                                </button>
                                <button
                                    type="submit"
                                    className="btn btn-primary"
                                    disabled={carryingOver || !carryOverTargetId}
                                >
                                    {carryingOver ? 'Copying...' : 'Carry Over'}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}

            {/* Edit Key Result Modal */}
            {editingKeyResult && (
                <KeyResultEditModal
                    key={editingKeyResult.id}
                    keyResult={editingKeyResult}
                    onClose={() => setEditingKeyResult(null)}
                    onSaved={async () => {
                        setEditingKeyResult(null);
                        await refreshObjectives();
                    }}
                />
            )}

            {/* Edit Objective Modal */}
            {editingObjective && (
                <div className="modal-overlay" onClick={() => setEditingObjective(null)}>
                    <div className="modal-content modal-sm" onClick={(e) => e.stopPropagation()}>
                        <div className="modal-header">
                            <h2>Edit Objective</h2>
                            <button
                                className="btn btn-ghost btn-icon"
                                onClick={() => setEditingObjective(null)}
                            >
                                <X size={20} />
                            </button>
                        </div>
                        <form onSubmit={handleSaveObjective}>
                            <div className="modal-body">
                                <div className="form-group">
                                    <label className="form-label">Title</label>
                                    <input
                                        type="text"
                                        className="form-input"
                                        value={editForm.title}
                                        onChange={(e) => setEditForm({ ...editForm, title: e.target.value })}
                                        required
                                    />
                                </div>
                                <div className="form-group">
                                    <label className="form-label">Status</label>
                                    <select
                                        className="form-input"
                                        value={editForm.statusId}
                                        onChange={(e) => setEditForm({ ...editForm, statusId: Number(e.target.value) })}
                                    >
                                        {STATUS_OPTIONS.map((status) => (
                                            <option key={status.id} value={status.id}>
                                                {status.label}
                                            </option>
                                        ))}
                                    </select>
                                    {Number(editForm.statusId) === STATUS_CANCELLED && (
                                        <span className="form-hint">
                                            A cancelled objective keeps its figure but stops counting towards
                                            your average, its company objective and any key result it was
                                            taken on from. It is not carried into the next period.
                                        </span>
                                    )}
                                </div>
                                {editChangesStatus && (
                                    <div className="form-group">
                                        <label className="form-label">Why</label>
                                        <textarea
                                            className="form-input"
                                            rows={3}
                                            maxLength={500}
                                            placeholder="Kept in the objective's history"
                                            value={editForm.note}
                                            onChange={(e) => setEditForm({ ...editForm, note: e.target.value })}
                                        />
                                    </div>
                                )}
                            </div>
                            <div className="modal-footer">
                                <button
                                    type="button"
                                    className="btn btn-secondary"
                                    onClick={() => setEditingObjective(null)}
                                >
                                    Cancel
                                </button>
                                <button
                                    type="submit"
                                    className="btn btn-primary"
                                    disabled={submitting || !editForm.title.trim()}
                                >
                                    {submitting ? 'Saving...' : 'Save'}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}

            {/* Link to Company Objective Modal */}
            {linkingObjective && (
                <div className="modal-overlay" onClick={() => setLinkingObjective(null)}>
                    <div className="modal-content modal-sm" onClick={(e) => e.stopPropagation()}>
                        <div className="modal-header">
                            <h2>Company Objective</h2>
                            <button
                                className="btn btn-ghost btn-icon"
                                onClick={() => setLinkingObjective(null)}
                            >
                                <X size={20} />
                            </button>
                        </div>
                        <form onSubmit={handleLinkCompanyObjective}>
                            <div className="modal-body">
                                <p className="form-hint">
                                    <strong>{linkingObjective.title}</strong> will count towards the
                                    company objective you pick, and its progress moves that
                                    objective's figure. Only company objectives in{' '}
                                    <strong>{selectedPeriod?.name}</strong> are offered.
                                </p>
                                <div className="form-group">
                                    <label className="form-label">Counts towards</label>
                                    <select
                                        className="form-input"
                                        value={linkTargetId}
                                        onChange={(e) => setLinkTargetId(e.target.value)}
                                        required
                                    >
                                        <option value="">Select a company objective</option>
                                        {companyObjectives.map((companyObjective) => (
                                            <option key={companyObjective.id} value={companyObjective.id}>
                                                {companyObjective.title}
                                            </option>
                                        ))}
                                    </select>
                                </div>
                            </div>
                            <div className="modal-footer">
                                <button
                                    type="button"
                                    className="btn btn-secondary"
                                    onClick={() => setLinkingObjective(null)}
                                >
                                    Cancel
                                </button>
                                <button
                                    type="submit"
                                    className="btn btn-primary"
                                    disabled={submitting || !linkTargetId}
                                >
                                    {submitting ? 'Saving...' : 'Save'}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}

            {/* Add Objective Modal */}
            {isAddModalOpen && (
                <div className="modal-overlay" onClick={() => setIsAddModalOpen(false)}>
                    <div className="modal-content modal-sm" onClick={(e) => e.stopPropagation()}>
                        <div className="modal-header">
                            <h2>Add New Objective</h2>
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
                                {canFileDepartmentObjectives && companyObjectives.length > 0 && (
                                    <div className="form-group">
                                        <label className="form-label">Company objective</label>
                                        <select
                                            className="form-input"
                                            value={newObjective.companyObjectiveId}
                                            onChange={(e) => setNewObjective({ ...newObjective, companyObjectiveId: e.target.value })}
                                        >
                                            <option value="">None - a personal objective</option>
                                            {companyObjectives.map((companyObjective) => (
                                                <option key={companyObjective.id} value={companyObjective.id}>
                                                    {companyObjective.title}
                                                </option>
                                            ))}
                                        </select>
                                        <span className="form-hint">
                                            Linked, this is a department objective: its progress counts
                                            towards the company objective. Only a department manager can
                                            file one.
                                        </span>
                                    </div>
                                )}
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

            {/* Add Key Result Modal */}
            {isAddKRModalOpen && (
                <div className="modal-overlay" onClick={() => setIsAddKRModalOpen(false)}>
                    <div className="modal-content modal-sm" onClick={(e) => e.stopPropagation()}>
                        <div className="modal-header">
                            <h2>Add Key Result</h2>
                            <button
                                className="btn btn-ghost btn-icon"
                                onClick={() => setIsAddKRModalOpen(false)}
                            >
                                <X size={20} />
                            </button>
                        </div>
                        <form onSubmit={handleAddKeyResult}>
                            <div className="modal-body">
                                <div className="form-group">
                                    <label className="form-label">Title</label>
                                    <input
                                        type="text"
                                        className="form-input"
                                        placeholder="Enter key result title"
                                        value={newKeyResult.title}
                                        onChange={(e) => setNewKeyResult({ ...newKeyResult, title: e.target.value })}
                                        required
                                    />
                                </div>
                                <div className="form-group">
                                    <label className="form-label">Target Date</label>
                                    <input
                                        type="date"
                                        className="form-input"
                                        value={newKeyResult.targetDate}
                                        onChange={(e) => setNewKeyResult({ ...newKeyResult, targetDate: e.target.value })}
                                        required
                                    />
                                </div>
                                <div className="form-group">
                                    <label className="form-label">Weight</label>
                                    <input
                                        type="number"
                                        className="form-input"
                                        min={1}
                                        max={100}
                                        value={newKeyResult.weight}
                                        onChange={(e) => setNewKeyResult({ ...newKeyResult, weight: Number(e.target.value) })}
                                        required
                                    />
                                    <span className="form-hint">
                                        How much this key result counts towards the objective. Leave it at 1
                                        for an equal share.
                                    </span>
                                </div>
                            </div>
                            <div className="modal-footer">
                                <button
                                    type="button"
                                    className="btn btn-secondary"
                                    onClick={() => setIsAddKRModalOpen(false)}
                                >
                                    Cancel
                                </button>
                                <button
                                    type="submit"
                                    className="btn btn-primary"
                                    disabled={submitting}
                                >
                                    {submitting ? 'Creating...' : 'Add Key Result'}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}
        </div>
    );
};

export default UserOKRs;
