/**
 * Team OKRs Page
 * 
 * Displays team/department level objectives
 */

import { useState, useEffect } from 'react';
import { useAuth } from '../../context/useAuth';
import { userService, okrObjectiveService } from '../../services';
import OKRCard from '../../components/OKR/OKRCard';
import ProgressBar from '../../components/OKR/ProgressBar';
import {
    Users,
    RefreshCw,
    AlertCircle,
    Target,
    TrendingUp,
    X,
    ChevronDown
} from 'lucide-react';
import './TeamOKRs.css';

const TeamOKRs = () => {
    const { getUserId, hasRole } = useAuth();

    // Manager veya Admin rolü olanlar takım OKR'larını düzenleyebilir/silebilir
    const isManager = hasRole('Manager') || hasRole('Admin');

    const [subordinates, setSubordinates] = useState([]);
    const [selectedUserId, setSelectedUserId] = useState(null);
    const [userOkrs, setUserOkrs] = useState([]);
    const [loading, setLoading] = useState(true);
    const [okrsLoading, setOkrsLoading] = useState(false);
    const [error, setError] = useState(null);

    useEffect(() => {
        fetchSubordinates();
    }, []);

    useEffect(() => {
        if (selectedUserId) {
            fetchUserOkrs(selectedUserId);
        }
    }, [selectedUserId]);

    const fetchSubordinates = async () => {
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
    };

    const fetchUserOkrs = async (userId) => {
        setOkrsLoading(true);

        try {
            const data = await okrObjectiveService.getByUserId(userId);
            setUserOkrs(Array.isArray(data) ? data : []);
        } catch (err) {
            console.error('Error fetching user OKRs:', err);
            setUserOkrs([]);
        } finally {
            setOkrsLoading(false);
        }
    };

    const calculateStats = () => {
        const totalOkrs = userOkrs.length;

        // Ağırlıklı ortalama hesapla
        const totalWeight = userOkrs.reduce((acc, okr) => acc + (okr.weight || 0), 0);
        const avgProgress = totalWeight > 0
            ? Math.round(userOkrs.reduce((acc, okr) => acc + ((okr.progress || 0) * (okr.weight || 0)), 0) / totalWeight)
            : 0;

        const completed = userOkrs.filter(okr => (okr.progress || 0) >= 100).length;

        return { totalOkrs, avgProgress, completed };
    };

    const handleProgressUpdate = async (objectiveId, newProgress) => {
        try {
            await okrObjectiveService.updateProgress(objectiveId, newProgress);
            if (selectedUserId) {
                await fetchUserOkrs(selectedUserId);
            }
        } catch (err) {
            console.error('Error updating progress:', err);
            setError('Failed to update progress. Please try again.');
        }
    };

    const handleKeyResultProgressUpdate = async (keyResultId, newProgress) => {
        try {
            const { keyResultService } = await import('../../services');
            await keyResultService.updateProgress(keyResultId, newProgress);
            if (selectedUserId) {
                await fetchUserOkrs(selectedUserId);
            }
        } catch (err) {
            console.error('Error updating key result progress:', err);
            setError('Failed to update Key Result progress. Please try again.');
        }
    };

    const handleDeleteObjective = async (id) => {
        if (!window.confirm('Are you sure you want to delete this objective?')) return;

        try {
            await okrObjectiveService.delete(id);
            if (selectedUserId) {
                await fetchUserOkrs(selectedUserId);
            }
        } catch (err) {
            console.error('Error deleting objective:', err);
            setError('Failed to delete objective. Please try again.');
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
                    View and manage your team members' objectives and key results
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
                                        showActions={isManager}
                                        expandable={true}
                                        canEditProgress={isManager}
                                        onDelete={isManager ? handleDeleteObjective : undefined}
                                        onProgressUpdate={isManager ? handleProgressUpdate : undefined}
                                        onKeyResultProgressUpdate={isManager ? handleKeyResultProgressUpdate : undefined}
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
        </div>
    );
};

export default TeamOKRs;
