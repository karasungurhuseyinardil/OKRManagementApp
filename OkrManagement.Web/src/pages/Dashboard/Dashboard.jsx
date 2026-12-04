/**
 * Dashboard Page
 *
 * How the selected period is going for one scope - me, my team, my department
 * or the company. Every figure comes from /api/Dashboard, which the mobile app
 * reads too, so both show the same numbers.
 */

import { useState, useEffect, useCallback, useRef, useMemo } from 'react';
import { useAuth } from '../../context/useAuth';
import { useFeedback } from '../../context/useFeedback';
import { useI18n } from '../../context/useI18n';
import { usePeriod } from '../../context/usePeriod';
import { dashboardService, userService } from '../../services';
import StatsCard from '../../components/OKR/StatsCard';
import ScopeSwitch from '../../components/Insights/ScopeSwitch';
import TrendChart from '../../components/Insights/TrendChart';
import HealthBar from '../../components/Insights/HealthBar';
import AttentionList from '../../components/Insights/AttentionList';
import AlignmentTree from '../../components/Insights/AlignmentTree';
import {
    Target,
    TrendingUp,
    Users,
    AlertCircle,
    RefreshCw,
    UserCheck,
    Shield,
    Clock,
    TriangleAlert,
    CalendarClock,
    Activity,
    Network,
    PieChart
} from 'lucide-react';
import './Dashboard.css';

// The dashboard re-reads itself on this beat, so a key result updated elsewhere
// shows up without a reload.
const REFRESH_INTERVAL = 30000;
const SCOPE_STORAGE_KEY = 'okr-dashboard-scope';

const Dashboard = () => {
    const { getUserName, hasPermission, isDepartmentManager } = useAuth();
    const { selectedPeriodId } = usePeriod();
    const { notifyError } = useFeedback();
    const { t, language } = useI18n();

    // Only the scopes the API would let this person read are offered.
    const scopes = useMemo(() => {
        const canReport = hasPermission('Reports.View');
        const leadsPeople = hasPermission('TeamOKRs.View') || hasPermission('OrganizationTree.View');

        return [
            'me',
            ...(leadsPeople || canReport ? ['team'] : []),
            ...(canReport || isDepartmentManager() ? ['department'] : []),
            ...(canReport ? ['company'] : [])
        ];
    }, [hasPermission, isDepartmentManager]);

    const [scope, setScope] = useState(() => localStorage.getItem(SCOPE_STORAGE_KEY) ?? 'me');
    const activeScope = scopes.includes(scope) ? scope : 'me';

    const [summary, setSummary] = useState(null);
    const [trend, setTrend] = useState([]);
    const [attention, setAttention] = useState({ behind: [], dueSoon: [] });
    const [alignment, setAlignment] = useState([]);
    const [userStats, setUserStats] = useState(null);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState(null);
    const [lastUpdated, setLastUpdated] = useState(null);

    // Only the first failure in a row becomes a message; otherwise an outage
    // would fill the notification box every 30 seconds.
    const failingRef = useRef(false);

    // Head counts belong with the user directory, so they follow its permission.
    const canSeeUserStats = hasPermission('Users.View');

    const fetchDashboardData = useCallback(async () => {
        setLoading(true);
        setError(null);

        const query = { periodId: selectedPeriodId, scope: activeScope };

        try {
            const [summaryData, trendData, attentionData, alignmentData, stats] = await Promise.all([
                dashboardService.getSummary(query),
                dashboardService.getTrend(query),
                dashboardService.getAttention(query),
                dashboardService.getAlignment(selectedPeriodId),
                canSeeUserStats ? userService.getStats() : Promise.resolve(null)
            ]);

            setSummary(summaryData);
            setTrend(trendData?.points ?? []);
            setAttention({ behind: attentionData?.behind ?? [], dueSoon: attentionData?.dueSoon ?? [] });
            setAlignment(alignmentData?.companyObjectives ?? []);
            setUserStats(stats);
            setLastUpdated(new Date());
            failingRef.current = false;
        } catch (err) {
            console.error('Error fetching dashboard data:', err);
            const message = err.response?.status === 403 ? 'insights.forbidden' : 'dashboard.loadFailed';
            setError(t(message));

            if (!failingRef.current) {
                notifyError(message);
            }
            failingRef.current = true;
        } finally {
            setLoading(false);
        }
    }, [selectedPeriodId, activeScope, canSeeUserStats, notifyError, t]);

    useEffect(() => {
        fetchDashboardData();
        const intervalId = setInterval(fetchDashboardData, REFRESH_INTERVAL);
        return () => clearInterval(intervalId);
    }, [fetchDashboardData]);

    const changeScope = (next) => {
        localStorage.setItem(SCOPE_STORAGE_KEY, next);
        setScope(next);
    };

    const formatLastUpdated = () =>
        lastUpdated?.toLocaleTimeString(language === 'tr' ? 'tr-TR' : 'en-US', {
            hour: '2-digit',
            minute: '2-digit',
            second: '2-digit'
        }) ?? '';

    if (loading && !lastUpdated) {
        return (
            <div className="loader-container">
                <div className="loader"></div>
            </div>
        );
    }

    const health = summary?.health ?? {};
    const behindCount = (health.atRisk ?? 0) + (health.offTrack ?? 0);

    return (
        <div className="dashboard-page animate-fadeIn">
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
                        <button className="btn btn-secondary" onClick={fetchDashboardData} disabled={loading}>
                            <RefreshCw size={18} className={loading ? 'spin' : ''} />
                            {t('common.refresh')}
                        </button>
                    </div>
                </div>
                <p className="page-subtitle">
                    {t('dashboard.welcome', { name: getUserName() || t('dashboard.userFallback') })}
                </p>
            </div>

            <div className="dashboard-filters">
                <ScopeSwitch scopes={scopes} value={activeScope} onChange={changeScope} />
                {summary && (
                    <span className="dashboard-period-note">
                        {t('insights.periodElapsed', { name: summary.periodName, percent: summary.elapsedPercent })}
                    </span>
                )}
            </div>

            {error && (
                <div className="dashboard-error">
                    <AlertCircle size={20} />
                    <span>{error}</span>
                    <button className="btn btn-sm btn-ghost" onClick={fetchDashboardData}>
                        {t('common.tryAgain')}
                    </button>
                </div>
            )}

            {summary && (
                <div className="stats-grid">
                    <StatsCard
                        title={t('insights.kpi.progress')}
                        value={`${summary.averageProgress}%`}
                        icon={TrendingUp}
                        color="primary"
                        subtitle={t('insights.kpi.progressSub', { expected: summary.expectedProgress })}
                    />
                    <StatsCard
                        title={t('insights.kpi.objectives')}
                        value={summary.objectiveCount}
                        icon={Target}
                        color="info"
                        subtitle={t('insights.kpi.objectivesSub', { count: summary.keyResultCount })}
                    />
                    <StatsCard
                        title={t('insights.kpi.behind')}
                        value={behindCount}
                        icon={TriangleAlert}
                        color="danger"
                        subtitle={t('insights.kpi.behindSub')}
                    />
                    <StatsCard
                        title={t('insights.kpi.dueSoon')}
                        value={summary.dueSoonCount}
                        icon={CalendarClock}
                        color="warning"
                        subtitle={t('insights.kpi.dueSoonSub')}
                    />
                </div>
            )}

            {canSeeUserStats && userStats && (
                <div className="stats-grid secondary">
                    <StatsCard title={t('dashboard.totalUsers')} value={userStats.totalUsers}
                        icon={Users} color="primary" subtitle={t('dashboard.totalUsersSubtitle')} />
                    <StatsCard title={t('dashboard.activeUsers')} value={userStats.activeUsers}
                        icon={UserCheck} color="success" subtitle={t('dashboard.activeUsersSubtitle')} />
                    <StatsCard title={t('dashboard.managers')} value={userStats.managerCount}
                        icon={Shield} color="warning" subtitle={t('dashboard.managersSubtitle')} />
                </div>
            )}

            <div className="dashboard-grid wide-left">
                <section className="dashboard-section">
                    <div className="section-header">
                        <h3><Activity size={20} />{t('insights.trend.title')}</h3>
                    </div>
                    <div className="section-content">
                        <TrendChart points={trend} />
                    </div>
                </section>

                <section className="dashboard-section">
                    <div className="section-header">
                        <h3><PieChart size={20} />{t('insights.health.title')}</h3>
                        <span className="section-count">
                            {t('dashboard.objectiveCount', { count: summary?.objectiveCount ?? 0 })}
                        </span>
                    </div>
                    <div className="section-content">
                        <HealthBar health={health} />
                    </div>
                </section>
            </div>

            <div className="dashboard-grid">
                <section className="dashboard-section">
                    <div className="section-header">
                        <h3><TriangleAlert size={20} />{t('insights.attention.behindTitle')}</h3>
                        <span className="section-count">{attention.behind.length}</span>
                    </div>
                    <div className="section-content">
                        <AttentionList items={attention.behind} emptyText={t('insights.attention.noneBehind')} />
                    </div>
                </section>

                <section className="dashboard-section">
                    <div className="section-header">
                        <h3><CalendarClock size={20} />{t('insights.attention.dueTitle')}</h3>
                        <span className="section-count">{attention.dueSoon.length}</span>
                    </div>
                    <div className="section-content">
                        <AttentionList items={attention.dueSoon} emptyText={t('insights.attention.noneDue')} />
                    </div>
                </section>
            </div>

            <section className="dashboard-section full-width">
                <div className="section-header">
                    <h3><Network size={20} />{t('insights.alignment.title')}</h3>
                    <span className="section-count">{t('insights.alignment.subtitle')}</span>
                </div>
                <div className="section-content">
                    <AlignmentTree nodes={alignment} />
                </div>
            </section>
        </div>
    );
};

export default Dashboard;
