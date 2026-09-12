/**
 * Reports Page
 *
 * How the selected period went: headline figures, then the same figures broken
 * down by department, with a CSV of the table.
 */

import { useState, useEffect, useCallback } from 'react';
import { usePeriod } from '../../context/usePeriod';
import { useFeedback } from '../../context/useFeedback';
import { useI18n } from '../../context/useI18n';
import { reportService } from '../../services';
import ProgressBar from '../../components/OKR/ProgressBar';
import {
    BarChart3,
    Download,
    Target,
    CheckCircle2,
    TriangleAlert,
    Building2,
    X
} from 'lucide-react';
import './Reports.css';

const Reports = () => {
    const { selectedPeriodId, selectedPeriod } = usePeriod();

    const [report, setReport] = useState(null);
    const [loading, setLoading] = useState(true);
    const { notifyError } = useFeedback();
    const { t } = useI18n();
    const [exporting, setExporting] = useState(false);

    const fetchReport = useCallback(async () => {
        if (!selectedPeriodId) {
            setReport(null);
            setLoading(false);
            return;
        }

        setLoading(true);

        try {
            setReport(await reportService.getPeriodReport(selectedPeriodId));
        } catch (err) {
            console.error('Error loading the period report:', err);
            // The sidebar hides the link without Reports.View, but the URL still
            // opens; say why rather than suggest trying again.
            notifyError(err.response?.status === 403
                ? t('reports.permissionNeeded')
                : t('reports.loadFailed'));
            setReport(null);
        } finally {
            setLoading(false);
        }
    }, [selectedPeriodId, notifyError, t]);

    useEffect(() => {
        fetchReport();
    }, [fetchReport]);

    const handleExport = async () => {
        setExporting(true);
        try {
            await reportService.downloadPeriodReport(
                selectedPeriodId,
                `okr-report-${selectedPeriod?.name ?? selectedPeriodId}.csv`
            );
        } catch (err) {
            console.error('Error exporting the report:', err);
            notifyError(t('reports.exportFailed'));
        } finally {
            setExporting(false);
        }
    };

    if (loading) {
        return (
            <div className="loader-container">
                <div className="loader"></div>
            </div>
        );
    }

    return (
        <div className="reports-page animate-fadeIn">
            {/* Page Header */}
            <div className="page-header">
                <div className="page-title-row">
                    <h1 className="page-title">
                        <BarChart3 size={32} className="title-icon" />
                        {t('reports.title')}
                    </h1>
                    <button
                        className="btn btn-primary"
                        onClick={handleExport}
                        disabled={exporting || !report}
                    >
                        <Download size={18} />
                        {exporting ? t('reports.exporting') : t('reports.exportCsv')}
                    </button>
                </div>
                <p className="page-subtitle">
                    {report
                        ? t('reports.range', {
                            name: report.periodName,
                            start: report.startDate?.slice(0, 10),
                            end: report.endDate?.slice(0, 10)
                        })
                        : t('reports.pickPeriod')}
                </p>
            </div>

            {report ? (
                <>
                    <div className="report-stats">
                        <div className="report-stat card">
                            <Building2 size={20} />
                            <span className="report-stat-value">{report.companyObjectiveCount}</span>
                            <span className="report-stat-label">{t('reports.companyOkrs')}</span>
                            <ProgressBar value={report.companyAverageProgress} size="sm" />
                        </div>
                        <div className="report-stat card">
                            <Target size={20} />
                            <span className="report-stat-value">{report.objectiveCount}</span>
                            <span className="report-stat-label">{t('reports.objectives')}</span>
                            {report.cancelledObjectiveCount > 0 && (
                                <span className="report-stat-label">
                                    {t('reports.cancelledNote', { count: report.cancelledObjectiveCount })}
                                </span>
                            )}
                            <ProgressBar value={report.averageProgress} size="sm" />
                        </div>
                        <div className="report-stat card">
                            <CheckCircle2 size={20} />
                            <span className="report-stat-value">{report.completedObjectiveCount}</span>
                            <span className="report-stat-label">{t('reports.completed')}</span>
                        </div>
                        <div className="report-stat card">
                            <TriangleAlert size={20} />
                            <span className="report-stat-value">{report.atRiskObjectiveCount}</span>
                            <span className="report-stat-label">{t('reports.atRisk')}</span>
                        </div>
                    </div>

                    <div className="table-container card">
                        <table className="admin-table">
                            <thead>
                                <tr>
                                    <th>{t('reports.department')}</th>
                                    <th>{t('reports.people')}</th>
                                    <th>{t('reports.objectives')}</th>
                                    <th>{t('reports.completed')}</th>
                                    <th>{t('reports.atRiskShort')}</th>
                                    <th>{t('reports.cancelled')}</th>
                                    <th>{t('reports.averageProgress')}</th>
                                </tr>
                            </thead>
                            <tbody>
                                {report.departments.map((department) => (
                                    <tr key={department.departmentName}>
                                        <td><strong>{department.departmentName}</strong></td>
                                        <td>{department.userCount}</td>
                                        <td>{department.objectiveCount}</td>
                                        <td>{department.completedObjectiveCount}</td>
                                        <td>{department.atRiskObjectiveCount}</td>
                                        <td>{department.cancelledObjectiveCount}</td>
                                        <td className="report-progress-cell">
                                            <ProgressBar value={department.averageProgress} size="sm" />
                                        </td>
                                    </tr>
                                ))}
                                {report.departments.length === 0 && (
                                    <tr>
                                        <td colSpan={7} className="report-empty">
                                            {t('reports.noneFiled')}
                                        </td>
                                    </tr>
                                )}
                            </tbody>
                        </table>
                    </div>
                </>
            ) : (
                <div className="empty-state card">
                    <BarChart3 size={48} />
                    <h3>{t('reports.noReportTitle')}</h3>
                    <p>{t('reports.noReportBody')}</p>
                </div>
            )}
        </div>
    );
};

export default Reports;
