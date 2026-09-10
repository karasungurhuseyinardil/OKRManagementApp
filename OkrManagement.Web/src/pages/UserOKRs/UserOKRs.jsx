/**
 * User OKRs Page (My OKRs)
 * 
 * Displays the current user's personal objectives and key results
 */

import { useState, useEffect, useCallback } from 'react';
import { useAuth } from '../../context/useAuth';
import { usePeriod } from '../../context/usePeriod';
import { okrObjectiveService, keyResultService, keyResultTransactionService } from '../../services';
import OKRCard from '../../components/OKR/OKRCard';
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
    CalendarArrowUp
} from 'lucide-react';
import './UserOKRs.css';

const UserOKRs = () => {
    const { getUserId } = useAuth();
    const { periods, selectedPeriod, selectedPeriodId, selectPeriod } = usePeriod();

    // A closed period is read-only. The API refuses the writes either way;
    // this keeps the page from offering them.
    const periodIsClosed = selectedPeriod?.isClosed === true;
    const [objectives, setObjectives] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState(null);
    const [isAddModalOpen, setIsAddModalOpen] = useState(false);
    const [isAddKRModalOpen, setIsAddKRModalOpen] = useState(false);
    const [selectedObjectiveId, setSelectedObjectiveId] = useState(null);
    const [newObjective, setNewObjective] = useState({ title: '', weight: 10, companyObjectiveId: 1 });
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

    // fetchObjectives changes with the selected period, so switching it in the
    // header re-reads the page.
    useEffect(() => {
        fetchObjectives();
    }, [fetchObjectives]);

    const handleAddObjective = async (e) => {
        e.preventDefault();
        setSubmitting(true);

        try {
            const userId = getUserId();
            await okrObjectiveService.create({
                ...newObjective,
                createdByUserId: userId,
                periodId: selectedPeriodId
            });
            setNewObjective({ title: '', weight: 10, companyObjectiveId: 1 });
            setIsAddModalOpen(false);
            await fetchObjectives();
        } catch (err) {
            console.error('Error creating objective:', err);
            setError('Failed to create objective. Please try again.');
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
            await fetchObjectives();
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
            await fetchObjectives();
        } catch (err) {
            console.error('Error deleting objective:', err);
            setError('Failed to delete objective. Please try again.');
        }
    };

    const handleProgressUpdate = async (objectiveId, newProgress) => {
        try {
            await okrObjectiveService.updateProgress(objectiveId, newProgress);
            await fetchObjectives();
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

            await fetchObjectives();
        } catch (err) {
            console.error('Error updating key result progress:', err);
            setError('Failed to update Key Result progress. Please try again.');
        }
    };

    const handleKeyResultWeightUpdate = async (keyResultId, weight) => {
        try {
            await keyResultService.update(keyResultId, { weight });
            await fetchObjectives();
        } catch (err) {
            console.error('Error updating key result weight:', err);
            setError('Failed to update the Key Result weight. Please try again.');
        }
    };

    const handleWeightUpdate = async (objectiveId, newWeight) => {
        try {
            await okrObjectiveService.updateWeight(objectiveId, newWeight);
            await fetchObjectives();
        } catch (err) {
            console.error('Error updating weight:', err);
            setError('Failed to update weight. Please try again.');
        }
    };

    const openAddKRModal = (objectiveId) => {
        setSelectedObjectiveId(objectiveId);
        setIsAddKRModalOpen(true);
    };

    // Calculate stats
    const calculateStats = () => {
        const total = objectives.length;

        // Ağırlıklı ortalama hesapla
        const totalWeight = objectives.reduce((acc, obj) => acc + (obj.weight || 0), 0);
        const avgProgress = totalWeight > 0
            ? Math.round(objectives.reduce((acc, obj) => acc + ((obj.progress || 0) * (obj.weight || 0)), 0) / totalWeight)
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
                                    onDelete={periodIsClosed ? undefined : handleDeleteObjective}
                                    onProgressUpdate={periodIsClosed ? undefined : handleProgressUpdate}
                                    onKeyResultProgressUpdate={periodIsClosed ? undefined : handleKeyResultProgressUpdate}
                                    onKeyResultWeightUpdate={periodIsClosed ? undefined : handleKeyResultWeightUpdate}
                                    onWeightUpdate={periodIsClosed ? undefined : handleWeightUpdate}
                                />
                                <button
                                    className="btn btn-secondary btn-sm add-kr-btn"
                                    onClick={() => openAddKRModal(objective.id)}
                                >
                                    <Plus size={16} />
                                    Add Key Result
                                </button>
                            </div>
                        ))}
                    </div>
                ) : (
                    <div className="empty-state card">
                        <Target size={64} />
                        <h3>No Objectives Yet</h3>
                        <p>Start by creating your first personal objective</p>
                        <button
                            className="btn btn-primary"
                            onClick={() => setIsAddModalOpen(true)}
                        >
                            <Plus size={18} />
                            Add Objective
                        </button>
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
