/**
 * Team OKRs Page
 * 
 * Displays team/department level objectives
 */

import { useState, useEffect, useCallback } from 'react';
import { useAuth } from '../../context/useAuth';
import { usePeriod } from '../../context/usePeriod';
import {
    userService,
    okrObjectiveService,
    keyResultService,
    keyResultTransactionService,
    suggestionService
} from '../../services';
import OKRCard from '../../components/OKR/OKRCard';
import KeyResultEditModal from '../../components/OKR/KeyResultEditModal';
import ProgressBar from '../../components/OKR/ProgressBar';
import {
    Users,
    RefreshCw,
    AlertCircle,
    Target,
    TrendingUp,
    X,
    ChevronDown,
    Send
} from 'lucide-react';
import './TeamOKRs.css';

const TeamOKRs = () => {
    const { getUserId, hasPermission } = useAuth();
    const { selectedPeriod, selectedPeriodId } = usePeriod();

    // Each control asks for the permission its endpoint asks for. A role name
    // would show a custom role nothing, and show a trimmed Manager role buttons
    // the API then refuses.
    const periodIsClosed = selectedPeriod?.isClosed === true;
    const canViewTeamOkrs = hasPermission('TeamOKRs.View');
    const canEditOkrs = hasPermission('TeamOKRs.Edit') && !periodIsClosed;
    const canAssignOkrs = hasPermission('TeamOKRs.Add');

    // Silme ayrı bir izin: API de TeamOKRs.Delete arıyor ve seed'de bu izin
    // Manager'da yok. Rolle kapılamak, verilmeyen yetkiyi arayüzde göstermek olurdu.
    const canDeleteOkrs = hasPermission('TeamOKRs.Delete') && !periodIsClosed;

    const [subordinates, setSubordinates] = useState([]);
    const [selectedUserId, setSelectedUserId] = useState(null);
    const [userOkrs, setUserOkrs] = useState([]);
    const [loading, setLoading] = useState(true);
    const [okrsLoading, setOkrsLoading] = useState(false);
    const [error, setError] = useState(null);
    const [isAssignModalOpen, setIsAssignModalOpen] = useState(false);
    const [myKeyResults, setMyKeyResults] = useState([]);
    const [selectedKeyResultId, setSelectedKeyResultId] = useState('');
    const [assigning, setAssigning] = useState(false);
    const [editingKeyResult, setEditingKeyResult] = useState(null);

    const fetchSubordinates = useCallback(async () => {
        setLoading(true);
        setError(null);

        try {
            const userId = getUserId();
            if (userId) {
                const result = await userService.getSubordinates(userId);
                const subordinatesList = result.Data || result.data || [];
                setSubordinates(Array.isArray(subordinatesList) ? subordinatesList : []);

                // Auto-select first subordinate
                if (subordinatesList.length > 0) {
                    setSelectedUserId(subordinatesList[0].id);
                }
            }
        } catch (err) {
            console.error('Error fetching subordinates:', err);
            setError('Failed to load team members. You might not have any subordinates.');
        } finally {
            setLoading(false);
        }
    }, [getUserId]);

    // Quiet after a change made on this page: no loader, which would replace the
    // list, unmount every card and close any that were open.
    const fetchUserOkrs = useCallback(async (userId, quiet = false) => {
        if (!quiet) {
            setOkrsLoading(true);
        }

        try {
            const data = await okrObjectiveService.getByUserId(userId, selectedPeriodId);
            setUserOkrs(Array.isArray(data) ? data : []);
        } catch (err) {
            console.error('Error fetching user OKRs:', err);
            if (quiet) {
                setError('Failed to reload the objectives. Please try again.');
            } else {
                setUserOkrs([]);
            }
        } finally {
            if (!quiet) {
                setOkrsLoading(false);
            }
        }
    }, [selectedPeriodId]);

    useEffect(() => {
        fetchSubordinates();
    }, [fetchSubordinates]);

    // Switching the period in the header re-reads the member's OKRs, because
    // fetchUserOkrs itself changes with the period.
    useEffect(() => {
        if (selectedUserId) {
            fetchUserOkrs(selectedUserId);
        }
    }, [selectedUserId, fetchUserOkrs]);

    const calculateStats = () => {
        const totalOkrs = userOkrs.length;

        // Ağırlıklı ortalama hesapla - vazgeçilen hedefler (3) sayılmaz
        const counted = userOkrs.filter((okr) => okr.statusId !== 3);
        const totalWeight = counted.reduce((acc, okr) => acc + (okr.weight || 0), 0);
        const avgProgress = totalWeight > 0
            ? Math.round(counted.reduce((acc, okr) => acc + ((okr.progress || 0) * (okr.weight || 0)), 0) / totalWeight)
            : 0;

        const completed = userOkrs.filter(okr => (okr.progress || 0) >= 100).length;

        return { totalOkrs, avgProgress, completed };
    };

    const handleProgressUpdate = async (objectiveId, newProgress) => {
        try {
            await okrObjectiveService.updateProgress(objectiveId, newProgress);
            if (selectedUserId) {
                await fetchUserOkrs(selectedUserId, true);
            }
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

            if (selectedUserId) {
                await fetchUserOkrs(selectedUserId, true);
            }
        } catch (err) {
            console.error('Error updating key result progress:', err);
            setError('Failed to update Key Result progress. Please try again.');
        }
    };

    const openAssignModal = async () => {
        setIsAssignModalOpen(true);
        setSelectedKeyResultId('');

        const userId = getUserId();
        if (!userId) return;

        try {
            const objectives = await okrObjectiveService.getByUserId(userId, selectedPeriodId);
            // The picker lists key results, so flatten the manager's own objectives.
            const keyResults = (Array.isArray(objectives) ? objectives : []).flatMap((okr) =>
                (okr.keyResults || []).map((kr) => ({
                    id: kr.id,
                    title: kr.title,
                    objectiveTitle: okr.title
                }))
            );
            setMyKeyResults(keyResults);
        } catch (err) {
            console.error('Error loading own key results:', err);
            setMyKeyResults([]);
        }
    };

    const handleAssign = async (e) => {
        e.preventDefault();
        if (!selectedKeyResultId || !selectedUserId) return;

        setAssigning(true);
        setError(null);

        try {
            await suggestionService.assign({
                keyResultId: Number(selectedKeyResultId),
                receiverIds: [selectedUserId]
            });
            setIsAssignModalOpen(false);
        } catch (err) {
            console.error('Error assigning key result:', err);
            setError(err.response?.data?.message || 'Failed to assign this Key Result. Please try again.');
        } finally {
            setAssigning(false);
        }
    };

    const handleKeyResultWeightUpdate = async (keyResultId, weight) => {
        try {
            await keyResultService.update(keyResultId, { weight });
            if (selectedUserId) {
                await fetchUserOkrs(selectedUserId, true);
            }
        } catch (err) {
            console.error('Error updating key result weight:', err);
            setError('Failed to update the Key Result weight. Please try again.');
        }
    };

    const handleDeleteObjective = async (id) => {
        if (!window.confirm('Are you sure you want to delete this objective?')) return;

        try {
            await okrObjectiveService.delete(id);
            if (selectedUserId) {
                await fetchUserOkrs(selectedUserId, true);
            }
        } catch (err) {
            console.error('Error deleting objective:', err);
            setError('Failed to delete objective. Please try again.');
        }
    };

    // Deleting someone else's key result asks for TeamOKRs.Delete, like
    // deleting their objective; the button only shows with it.
    const handleDeleteKeyResult = async (keyResult) => {
        if (!window.confirm(`Delete "${keyResult.title}"?`)) return;

        try {
            await keyResultService.delete(keyResult.id);
            if (selectedUserId) {
                await fetchUserOkrs(selectedUserId, true);
            }
        } catch (err) {
            console.error('Error deleting key result:', err);
            setError(err.response?.data?.message || 'Failed to delete the Key Result. Please try again.');
        }
    };

    const stats = calculateStats();
    const selectedUser = subordinates.find(s => s.id === selectedUserId);

    if (loading) {
        return (
            <div className="loader-container">
                <div className="loader"></div>
            </div>
        );
    }

    // Reading a team member's objectives asks for TeamOKRs.View. Without it the
    // list would come back refused and look like a member with no objectives.
    if (!canViewTeamOkrs) {
        return (
            <div className="team-okrs-page animate-fadeIn">
                <div className="empty-state card" style={{ padding: 'var(--space-16)' }}>
                    <Users size={64} />
                    <h3>Team OKRs are not available to you</h3>
                    <p>Viewing your team&apos;s objectives needs the TeamOKRs.View permission.</p>
                </div>
            </div>
        );
    }

    return (
        <div className="team-okrs-page animate-fadeIn">
            {/* Page Header */}
            <div className="page-header">
                <div className="page-title-row">
                    <h1 className="page-title">
                        <Users size={32} className="title-icon" />
                        Team OKRs
                    </h1>
                    <button
                        className="btn btn-secondary"
                        onClick={fetchSubordinates}
                    >
                        <RefreshCw size={18} />
                        Refresh
                    </button>
                </div>
                <p className="page-subtitle">
                    {periodIsClosed
                        ? `${selectedPeriod?.name} is closed - your team's objectives in it are read-only`
                        : "View and manage your team members' objectives and key results"}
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

            {subordinates.length > 0 ? (
                <div className="team-content">
                    {/* Team Members Sidebar */}
                    <div className="team-sidebar card">
                        <div className="sidebar-header">
                            <h3>Team Members</h3>
                            <span className="member-count">{subordinates.length}</span>
                        </div>
                        <div className="members-list">
                            {subordinates.map((member) => (
                                <button
                                    key={member.id}
                                    className={`member-item ${selectedUserId === member.id ? 'active' : ''}`}
                                    onClick={() => setSelectedUserId(member.id)}
                                >
                                    <div className="member-avatar">
                                        {(member.firstName || member.name || 'U')[0].toUpperCase()}
                                    </div>
                                    <div className="member-info">
                                        <span className="member-name">
                                            {member.firstName ? `${member.firstName} ${member.lastName || ''}` : member.name || 'User'}
                                        </span>
                                        <span className="member-department">{member.departmentName || 'Team Member'}</span>
                                    </div>
                                    <ChevronDown size={16} className="member-arrow" />
                                </button>
                            ))}
                        </div>
                    </div>

                    {/* OKRs Content */}
                    <div className="okrs-content">
                        {selectedUser && (
                            <div className="selected-user-header">
                                <div className="user-info">
                                    <div className="user-avatar-lg">
                                        {(selectedUser.firstName || selectedUser.name || 'U')[0].toUpperCase()}
                                    </div>
                                    <div>
                                        <h2>
                                            {selectedUser.firstName
                                                ? `${selectedUser.firstName} ${selectedUser.lastName || ''}`
                                                : selectedUser.name || 'User'}
                                        </h2>
                                        <p>{selectedUser.departmentName || 'Team Member'}</p>
                                    </div>
                                </div>

                                {canAssignOkrs && (
                                    <button
                                        className="btn btn-primary btn-sm assign-btn"
                                        onClick={openAssignModal}
                                    >
                                        <Send size={16} />
                                        Assign OKR
                                    </button>
                                )}

                                <div className="user-stats">
                                    <div className="user-stat">
                                        <Target size={20} />
                                        <span className="stat-value">{stats.totalOkrs}</span>
                                        <span className="stat-label">OKRs</span>
                                    </div>
                                    <div className="user-stat">
                                        <TrendingUp size={20} />
                                        <span className="stat-value">{stats.avgProgress}%</span>
                                        <span className="stat-label">Progress</span>
                                    </div>
                                </div>
                            </div>
                        )}

                        {/* Progress Bar */}
                        <div className="progress-section card">
                            <div className="progress-header">
                                <span>Overall Progress</span>
                                <span className="progress-value">{stats.avgProgress}%</span>
                            </div>
                            <ProgressBar value={stats.avgProgress} size="lg" />
                        </div>

                        {/* OKRs List */}
                        {okrsLoading ? (
                            <div className="loader-container" style={{ minHeight: 200 }}>
                                <div className="loader"></div>
                            </div>
                        ) : userOkrs.length > 0 ? (
                            <div className="okrs-list">
                                {userOkrs.map((okr) => (
                                    <OKRCard
                                        key={okr.id}
                                        objective={okr}
                                        showActions={canEditOkrs || canDeleteOkrs}
                                        expandable={true}
                                        canEditProgress={canEditOkrs}
                                        onDelete={canDeleteOkrs ? handleDeleteObjective : undefined}
                                        onProgressUpdate={canEditOkrs ? handleProgressUpdate : undefined}
                                        onKeyResultProgressUpdate={canEditOkrs ? handleKeyResultProgressUpdate : undefined}
                                        onKeyResultWeightUpdate={canEditOkrs ? handleKeyResultWeightUpdate : undefined}
                                        onKeyResultEdit={canEditOkrs ? setEditingKeyResult : undefined}
                                        onKeyResultDelete={canDeleteOkrs ? handleDeleteKeyResult : undefined}
                                    />
                                ))}
                            </div>
                        ) : (
                            <div className="empty-state card">
                                <Target size={48} />
                                <h3>No OKRs Found</h3>
                                <p>This team member doesn't have any objectives yet.</p>
                            </div>
                        )}
                    </div>
                </div>
            ) : (
                <div className="empty-state card" style={{ padding: 'var(--space-16)' }}>
                    <Users size={64} />
                    <h3>No Team Members</h3>
                    <p>You don't have any subordinates or team members to view.</p>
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
                        if (selectedUserId) {
                            await fetchUserOkrs(selectedUserId, true);
                        }
                    }}
                />
            )}

            {/* Assign Key Result Modal */}
            {isAssignModalOpen && (
                <div className="modal-overlay" onClick={() => setIsAssignModalOpen(false)}>
                    <div className="modal-content modal-sm" onClick={(e) => e.stopPropagation()}>
                        <div className="modal-header">
                            <h2>Assign Key Result</h2>
                            <button
                                className="btn btn-ghost btn-icon"
                                onClick={() => setIsAssignModalOpen(false)}
                            >
                                <X size={20} />
                            </button>
                        </div>
                        <form onSubmit={handleAssign}>
                            <div className="modal-body">
                                <p className="modal-hint">
                                    {selectedUser
                                        ? `${selectedUser.firstName || selectedUser.name || 'This member'} decides whether to accept it.`
                                        : 'The member decides whether to accept it.'}
                                </p>
                                <div className="form-group">
                                    <label className="form-label">Key Result</label>
                                    <select
                                        className="form-input"
                                        value={selectedKeyResultId}
                                        onChange={(e) => setSelectedKeyResultId(e.target.value)}
                                        required
                                    >
                                        <option value="">Select one of your key results</option>
                                        {myKeyResults.map((kr) => (
                                            <option key={kr.id} value={kr.id}>
                                                {kr.title} ({kr.objectiveTitle})
                                            </option>
                                        ))}
                                    </select>
                                </div>
                                {myKeyResults.length === 0 && (
                                    <p className="modal-hint">
                                        You have no key results to assign yet. Create one under My OKRs first.
                                    </p>
                                )}
                            </div>
                            <div className="modal-footer">
                                <button
                                    type="button"
                                    className="btn btn-secondary"
                                    onClick={() => setIsAssignModalOpen(false)}
                                >
                                    Cancel
                                </button>
                                <button
                                    type="submit"
                                    className="btn btn-primary"
                                    disabled={assigning || !selectedKeyResultId}
                                >
                                    {assigning ? 'Sending...' : 'Send'}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}
        </div>
    );
};

export default TeamOKRs;
