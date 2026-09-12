/**
 * Dashboard Page
 * 
 * Main dashboard showing OKR overview and statistics with live API data
 */

import { useState, useEffect, useCallback, useRef } from 'react';
import { useAuth } from '../../context/useAuth';
import { useFeedback } from '../../context/useFeedback';
import { useI18n } from '../../context/useI18n';
import { usePeriod } from '../../context/usePeriod';
import { companyObjectiveService, okrObjectiveService, userService } from '../../services';
import StatsCard from '../../components/OKR/StatsCard';
import ProgressBar from '../../components/OKR/ProgressBar';
import {
    Target,
    TrendingUp,
    Users,
    Award,
    Building2,
    AlertCircle,
    RefreshCw,
    UserCheck,
    Shield,
    Clock
} from 'lucide-react';
import './Dashboard.css';

const Dashboard = () => {
    const { getUserName, getUserId, hasPermission } = useAuth();
    const { selectedPeriodId } = usePeriod();
    const [companyOkrs, setCompanyOkrs] = useState([]);
    const [userOkrs, setUserOkrs] = useState([]);
    const [userStats, setUserStats] = useState({ totalUsers: 0, activeUsers: 0, adminCount: 0, managerCount: 0 });
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState(null);
    const [lastUpdated, setLastUpdated] = useState(null);
    const { notifyError } = useFeedback();
    const { t, language } = useI18n();

    // The dashboard re-reads itself every 30 seconds. Only the first failure in
    // a row becomes a message; otherwise an outage would fill the notification
    // box. The banner with its Try Again stays for as long as it lasts.
    const failingRef = useRef(false);

    // Auto-refresh interval (30 seconds)
    const REFRESH_INTERVAL = 30000;

    const fetchDashboardData = useCallback(async () => {
        setLoading(true);
        setError(null);

        try {
            // Fetch all data in parallel
            const [companyData, stats] = await Promise.all([
                companyObjectiveService.getAll(selectedPeriodId),
                userService.getStats()
            ]);

            setCompanyOkrs(Array.isArray(companyData) ? companyData : []);

            setUserStats(stats);

            // Fetch user objectives if logged in
            const userId = getUserId();
            if (userId) {
                try {
                    const userData = await okrObjectiveService.getByUserId(userId, selectedPeriodId);
                    setUserOkrs(Array.isArray(userData) ? userData : []);
                } catch {
                    // The user simply has no objectives yet.
                    setUserOkrs([]);
                }
            }

            setLastUpdated(new Date());
            failingRef.current = false;
        } catch (err) {
            console.error('Error fetching dashboard data:', err);
            setError(t('dashboard.loadFailed'));

            if (!failingRef.current) {
                notifyError(t('dashboard.loadFailed'));
            }
            failingRef.current = true;
        } finally {
            setLoading(false);
        }
    }, [getUserId, selectedPeriodId, notifyError, t]);

    useEffect(() => {
        fetchDashboardData();

        // Set up auto-refresh
        const intervalId = setInterval(fetchDashboardData, REFRESH_INTERVAL);

        // Cleanup on unmount
        return () => clearInterval(intervalId);
    }, [fetchDashboardData]);

    // Calculate statistics from live data
    const calculateStats = () => {
        const totalCompanyOkrs = companyOkrs.length;
        const totalUserOkrs = userOkrs.length;
        // Counted by the API; the client never sees the full user list.
        const { totalUsers, adminCount, managerCount, activeUsers } = userStats;

        // Calculate average progress
        const companyProgress = companyOkrs.reduce((acc, okr) => acc + (okr.progress || 0), 0);
        const avgCompanyProgress = totalCompanyOkrs > 0 ? companyProgress / totalCompanyOkrs : 0;

        // A cancelled objective (3) keeps its figure but counts towards nothing.
        const countedUserOkrs = userOkrs.filter(okr => okr.statusId !== 3);
        const userProgress = countedUserOkrs.reduce((acc, okr) => acc + (okr.progress || 0), 0);
        const avgUserProgress = countedUserOkrs.length > 0 ? userProgress / countedUserOkrs.length : 0;

        // Count OKRs at risk (progress < 40%)
        const atRisk = [...companyOkrs, ...countedUserOkrs].filter(okr => (okr.progress || 0) < 40).length;

        // Count completed (progress >= 100%)
        const completed = [...companyOkrs, ...countedUserOkrs].filter(okr => (okr.progress || 0) >= 100).length;

        // Count in progress (40% <= progress < 100%)
        const inProgress = [...companyOkrs, ...countedUserOkrs].filter(okr => {
            const progress = okr.progress || 0;
            return progress >= 40 && progress < 100;
        }).length;

        return {
            totalCompanyOkrs,
            totalUserOkrs,
            totalUsers,
            adminCount,
            managerCount,
            activeUsers,
            avgCompanyProgress: Math.round(avgCompanyProgress),
            avgUserProgress: Math.round(avgUserProgress),
            atRisk,
            completed,
            inProgress
        };
    };

    const stats = calculateStats();
    // Head counts belong with the user directory, so they follow its permission
    // rather than the Admin role name.
    const canSeeUserStats = hasPermission('Users.View');

    // Format last updated time
    const formatLastUpdated = () => {
        if (!lastUpdated) return '';
        return lastUpdated.toLocaleTimeString(language === 'tr' ? 'tr-TR' : 'en-US', {
            hour: '2-digit',
            minute: '2-digit',
            second: '2-digit'
        });
    };

    if (loading && !lastUpdated) {
        return (
            <div className="loader-container">
                <div className="loader"></div>
            </div>
        );
    }

    return (
        <div className="dashboard-page animate-fadeIn">
            {/* Page Header */}
            <div className="page-header">
                <div className="page-title-row">
                    <h1 className="page-title">
                        <Target size={32} className="title-icon" />
                        {t('dashboard.title')}
                    </h1>
                    <div className="header-actions">
                        {lastUpdated && (
                            <span className="last-updated">
                                <Clock size={14} />
                                {t('dashboard.lastUpdated', { time: formatLastUpdated() })}
                            </span>
                        )}
                        <button
                            className="btn btn-secondary"
                            onClick={fetchDashboardData}
                            disabled={loading}
                        >
                            <RefreshCw size={18} className={loading ? 'spin' : ''} />
                            {t('common.refresh')}
                        </button>
                    </div>
                </div>
                <p className="page-subtitle">
                    {t('dashboard.welcome', {
                        name: getUserName() || t('dashboard.userFallback')
                    })}
                </p>
            </div>

            {/* Error Message */}
            {
                error && (
                    <div className="dashboard-error">
                        <AlertCircle size={20} />
                        <span>{error}</span>
                        <button className="btn btn-sm btn-ghost" onClick={fetchDashboardData}>
                            {t('common.tryAgain')}
                        </button>
                    </div>
                )
            }

            {/* Stats Grid */}
            <div className="stats-grid">
                <StatsCard
                    title={t('dashboard.companyOkrs')}
                    value={stats.totalCompanyOkrs}
                    icon={Building2}
                    color="primary"
                    subtitle={t('dashboard.companyOkrsSubtitle')}
                />
                <StatsCard
                    title={t('dashboard.myOkrs')}
                    value={stats.totalUserOkrs}
                    icon={Target}
                    color="info"
                    subtitle={t('dashboard.myOkrsSubtitle')}
                />
                <StatsCard
                    title={t('dashboard.averageProgress')}
                    value={`${stats.avgCompanyProgress}%`}
                    icon={TrendingUp}
                    color="warning"
                    subtitle={t('dashboard.averageProgressSubtitle')}
                />
                <StatsCard
                    title={t('dashboard.completed')}
                    value={stats.completed}
                    icon={Award}
                    color="success"
                    subtitle={t('dashboard.completedSubtitle')}
                />
            </div>

            {/* Secondary Stats Grid - for whoever may see the user directory */}
            {
                canSeeUserStats && (
                    <div className="stats-grid secondary">
                        <StatsCard
                            title={t('dashboard.totalUsers')}
                            value={stats.totalUsers}
                            icon={Users}
                            color="primary"
                            subtitle={t('dashboard.totalUsersSubtitle')}
                        />
                        <StatsCard
                            title={t('dashboard.activeUsers')}
                            value={stats.activeUsers}
                            icon={UserCheck}
                            color="success"
                            subtitle={t('dashboard.activeUsersSubtitle')}
                        />
                        <StatsCard
                            title={t('dashboard.managers')}
                            value={stats.managerCount}
                            icon={Shield}
                            color="warning"
                            subtitle={t('dashboard.managersSubtitle')}
                        />
                        <StatsCard
                            title={t('dashboard.atRisk')}
                            value={stats.atRisk}
                            icon={AlertCircle}
                            color="danger"
                            subtitle={t('dashboard.atRiskSubtitle')}
                        />
                    </div>
                )
            }

            {/* Main Content Grid */}
            <div className="dashboard-grid">
                {/* Company OKRs Overview */}
                <div className="dashboard-section">
                    <div className="section-header">
                        <h3>
                            <Building2 size={20} />
                            {t('dashboard.companyOkrs')}
                        </h3>
                        <span className="section-count">
                            {t('dashboard.objectiveCount', { count: stats.totalCompanyOkrs })}
                        </span>
                    </div>

                    <div className="section-content">
                        {companyOkrs.length > 0 ? (
                            <div className="okr-summary-list">
                                {companyOkrs.slice(0, 5).map((okr) => (
                                    <div key={okr.id} className="okr-summary-item">
                                        <div className="okr-summary-info">
                                            <span className="okr-summary-title">{okr.title}</span>
                                            <span className="okr-summary-weight">
                                                {t('dashboard.weight', { weight: okr.weight })}
                                            </span>
                                        </div>
                                        <div className="okr-summary-progress">
                                            <ProgressBar value={okr.progress || 0} size="sm" />
                                        </div>
                                    </div>
                                ))}
                            </div>
                        ) : (
                            <div className="empty-state">
                                <Building2 size={48} />
                                <p>{t('dashboard.noCompanyOkrs')}</p>
                            </div>
                        )}
                    </div>
                </div>

                {/* My OKRs Overview */}
                <div className="dashboard-section">
                    <div className="section-header">
                        <h3>
                            <Target size={20} />
                            {t('dashboard.myOkrs')}
                        </h3>
                        <span className="section-count">
                            {t('dashboard.objectiveCount', { count: stats.totalUserOkrs })}
                        </span>
                    </div>

                    <div className="section-content">
                        {userOkrs.length > 0 ? (
                            <div className="okr-summary-list">
                                {userOkrs.slice(0, 5).map((okr) => (
                                    <div key={okr.id} className="okr-summary-item">
                                        <div className="okr-summary-info">
                                            <span className="okr-summary-title">{okr.title}</span>
                                            <span className="okr-summary-weight">
                                                {t('dashboard.weight', { weight: okr.weight })}
                                            </span>
                                        </div>
                                        <div className="okr-summary-progress">
                                            <ProgressBar value={okr.progress || 0} size="sm" />
                                        </div>
                                    </div>
                                ))}
                            </div>
                        ) : (
                            <div className="empty-state">
                                <Target size={48} />
                                <p>{t('dashboard.noPersonalOkrs')}</p>
                            </div>
                        )}
                    </div>
                </div>
            </div>

            {/* Progress Overview */}
            <div className="dashboard-section full-width">
                <div className="section-header">
                    <h3>
                        <TrendingUp size={20} />
                        {t('dashboard.overallProgress')}
                    </h3>
                </div>
                <div className="section-content">
                    <div className="progress-overview-grid">
                        <div className="progress-overview-item">
                            <div className="progress-overview-header">
                                <span className="progress-label-text">{t('dashboard.companyProgress')}</span>
                                <span className="progress-percentage">{stats.avgCompanyProgress}%</span>
                            </div>
                            <ProgressBar value={stats.avgCompanyProgress} size="lg" />
                        </div>
                        <div className="progress-overview-item">
                            <div className="progress-overview-header">
                                <span className="progress-label-text">{t('dashboard.personalProgress')}</span>
                                <span className="progress-percentage">{stats.avgUserProgress}%</span>
                            </div>
                            <ProgressBar value={stats.avgUserProgress} size="lg" />
                        </div>
                    </div>
                </div>
            </div>

            {/* OKR Status Summary */}
            <div className="dashboard-section full-width">
                <div className="section-header">
                    <h3>
                        <Award size={20} />
                        {t('dashboard.statusSummary')}
                    </h3>
                </div>
                <div className="section-content">
                    <div className="status-summary-grid">
                        <div className="status-summary-item completed">
                            <div className="status-icon">
                                <Award size={24} />
                            </div>
                            <div className="status-info">
                                <span className="status-value">{stats.completed}</span>
                                <span className="status-label">{t('dashboard.completed')}</span>
                            </div>
                        </div>
                        <div className="status-summary-item in-progress">
                            <div className="status-icon">
                                <TrendingUp size={24} />
                            </div>
                            <div className="status-info">
                                <span className="status-value">{stats.inProgress}</span>
                                <span className="status-label">{t('dashboard.inProgress')}</span>
                            </div>
                        </div>
                        <div className="status-summary-item at-risk">
                            <div className="status-icon">
                                <AlertCircle size={24} />
                            </div>
                            <div className="status-info">
                                <span className="status-value">{stats.atRisk}</span>
                                <span className="status-label">{t('dashboard.atRisk')}</span>
                            </div>
                        </div>
                    </div>
                </div>
            </div>
        </div >
    );
};

export default Dashboard;
