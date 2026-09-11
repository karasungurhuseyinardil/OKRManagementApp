/**
 * Reports Page
 *
 * How the selected period went: headline figures, then the same figures broken
 * down by department, with a CSV of the table.
 */

import { useState, useEffect, useCallback } from 'react';
import { usePeriod } from '../../context/usePeriod';
import { reportService } from '../../services';
import ProgressBar from '../../components/OKR/ProgressBar';
import {
    BarChart3,
    AlertCircle,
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
    const [error, setError] = useState(null);
    const [exporting, setExporting] = useState(false);

    const fetchReport = useCallback(async () => {
        if (!selectedPeriodId) {
            setReport(null);
            setLoading(false);
            return;
        }

        setLoading(true);
        setError(null);

        try {
            setReport(await reportService.getPeriodReport(selectedPeriodId));
        } catch (err) {
            console.error('Error loading the period report:', err);
            // The sidebar hides the link without Reports.View, but the URL still
            // opens; say why rather than suggest trying again.
            setError(err.response?.status === 403
                ? 'Reports need the Reports.View permission.'
                : 'Failed to load the report. Please try again.');
            setReport(null);
        } finally {
            setLoading(false);
        }
    }, [selectedPeriodId]);

    useEffect(() => {
        fetchReport();
    }, [fetchReport]);

    const handleExport = async () => {
        setExporting(true);
        setError(null);
        try {
            await reportService.downloadPeriodReport(
                selectedPeriodId,
                `okr-report-${selectedPeriod?.name ?? selectedPeriodId}.csv`
            );
        } catch (err) {
            console.error('Error exporting the report:', err);
            setError('Failed to export the report. Please try again.');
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
                        Reports
                    </h1>
                    <button
                        className="btn btn-primary"
                        onClick={handleExport}
                        disabled={exporting || !report}
                    >
                        <Download size={18} />
                        {exporting ? 'Exporting...' : 'Export CSV'}
                    </button>
                </div>
                <p className="page-subtitle">
                    {report
                        ? `${report.periodName} · ${report.startDate?.slice(0, 10)} to ${report.endDate?.slice(0, 10)}`
                        : 'Pick a period from the header to see how it went'}
                </p>
            </div>

            {/* Error Message */}
            {error && (
                <div className="error-message">
                    <AlertCircle size={20} />
                    <span>{error}</span>
                    <button className="btn btn-sm btn-ghost" onClick={() => setError(null)}>
                        <X size={16} />
                    </button>
                </div>
            )}

            {report ? (
                <>
                    <div className="report-stats">
                        <div className="report-stat card">
                            <Building2 size={20} />
                            <span className="report-stat-value">{report.companyObjectiveCount}</span>
                            <span className="report-stat-label">Company OKRs</span>
                            <ProgressBar value={report.companyAverageProgress} size="sm" />
                        </div>
                        <div className="report-stat card">
                            <Target size={20} />
                            <span className="report-stat-value">{report.objectiveCount}</span>
                            <span className="report-stat-label">Objectives</span>
                            {report.cancelledObjectiveCount > 0 && (
                                <span className="report-stat-label">
                                    {report.cancelledObjectiveCount} cancelled, left out of the average
                                </span>
                            )}
                            <ProgressBar value={report.averageProgress} size="sm" />
                        </div>
                        <div className="report-stat card">
                            <CheckCircle2 size={20} />
                            <span className="report-stat-value">{report.completedObjectiveCount}</span>
                            <span className="report-stat-label">Completed</span>
                        </div>
                        <div className="report-stat card">
                            <TriangleAlert size={20} />
                            <span className="report-stat-value">{report.atRiskObjectiveCount}</span>
                            <span className="report-stat-label">At risk (under 40%)</span>
                        </div>
                    </div>

                    <div className="table-container card">
                        <table className="admin-table">
                            <thead>
                                <tr>
                                    <th>Department</th>
                                    <th>People</th>
                                    <th>Objectives</th>
                                    <th>Completed</th>
                                    <th>At risk</th>
                                    <th>Cancelled</th>
                                    <th>Average progress</th>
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
                                            No objectives were filed in this period.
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
                    <h3>No Report</h3>
                    <p>There is nothing to report for the selected period.</p>
                </div>
            )}
        </div>
    );
};

export default Reports;
