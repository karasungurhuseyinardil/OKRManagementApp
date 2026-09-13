/**
 * Company OKRs Page
 * 
 * Displays all company-level objectives and their key results
 */

import { useState, useEffect, useCallback } from 'react';
import { useAuth } from '../../context/useAuth';
import { usePeriod } from '../../context/usePeriod';
import { companyObjectiveService } from '../../services';
import { useFeedback } from '../../context/useFeedback';
import { useFormGuard } from '../../context/useFormGuard';
import { useI18n } from '../../context/useI18n';
import OKRCard from '../../components/OKR/OKRCard';
import ProgressBar from '../../components/OKR/ProgressBar';
import {
    Building2,
    Plus,
    RefreshCw,
    TrendingUp,
    Target,
    X,
    Edit2,
    Check,
    Trash2,
    CalendarArrowUp
} from 'lucide-react';
import './CompanyOKRs.css';

const CompanyOKRs = () => {
    const { hasPermission } = useAuth();
    const { periods, selectedPeriod, selectedPeriodId, selectPeriod } = usePeriod();

    // A closed period is read-only. The API refuses the writes either way;
    // this keeps the page from offering them.
    const periodIsClosed = selectedPeriod?.isClosed === true;

    // Yetki kontrolleri, rol adına değil izin matrisine bakar: API de aynı
    // CompanyOKRs modülüne bakıyor. Seed'de bu izinler yalnızca Admin'de.
    const canAdd = hasPermission('CompanyOKRs.Add');
    const canEdit = hasPermission('CompanyOKRs.Edit');
    const canDelete = hasPermission('CompanyOKRs.Delete');

    const [objectives, setObjectives] = useState([]);
    const [loading, setLoading] = useState(true);
    const { notifyError, confirm } = useFeedback();
    const guard = useFormGuard();
    const { t } = useI18n();
    const [selectedObjective, setSelectedObjective] = useState(null);
    const [isModalOpen, setIsModalOpen] = useState(false);
    const [isAddModalOpen, setIsAddModalOpen] = useState(false);
    const [newObjective, setNewObjective] = useState({ title: '', weight: 10 });
    const [submitting, setSubmitting] = useState(false);
    const [editingProgressId, setEditingProgressId] = useState(null);
    const [tempProgress, setTempProgress] = useState(0);
    const [isCarryOverModalOpen, setIsCarryOverModalOpen] = useState(false);
    const [carryOverTargetId, setCarryOverTargetId] = useState('');
    const [carryingOver, setCarryingOver] = useState(false);
    const [carryOverSummary, setCarryOverSummary] = useState(null);

    const fetchObjectives = useCallback(async () => {
        setLoading(true);

        try {
            const data = await companyObjectiveService.getAll(selectedPeriodId);
            setObjectives(Array.isArray(data) ? data : []);
        } catch (err) {
            console.error('Error fetching company objectives:', err);
            notifyError('companyOkrs.loadFailed');
        } finally {
            setLoading(false);
        }
    }, [selectedPeriodId, notifyError]);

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
            notifyError('companyOkrs.detailFailed');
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
            notifyError('companyOkrs.createFailed');
        } finally {
            setSubmitting(false);
        }
    };

    const handleDeleteObjective = async (id) => {
        const confirmed = await confirm({
            title: t('companyOkrs.confirmDeleteTitle'),
            message: t('companyOkrs.confirmDeleteMessage'),
            confirmLabel: t('common.delete'),
            danger: true
        });
        if (!confirmed) return;

        try {
            await companyObjectiveService.delete(id);
            await fetchObjectives();
        } catch (err) {
            console.error('Error deleting objective:', err);
            notifyError('companyOkrs.deleteFailed');
        }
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

        try {
            const summary = await companyObjectiveService.carryOver({
                fromPeriodId: selectedPeriodId,
                toPeriodId: Number(carryOverTargetId)
            });

            setCarryOverSummary(summary);

            // Follow the work: the copies are in the other cycle, not this one.
            if (summary.copiedCount > 0) {
                selectPeriod(Number(carryOverTargetId));
                setIsCarryOverModalOpen(false);
            }
        } catch (err) {
            console.error('Error carrying company objectives over:', err);
            notifyError(err.response?.data?.message || 'companyOkrs.carryOverFailed');
        } finally {
            setCarryingOver(false);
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
            notifyError('companyOkrs.progressFailed');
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
                        {t('companyOkrs.title')}
                    </h1>
                    <div className="header-actions">
                        <button
                            className="btn btn-secondary"
                            onClick={fetchObjectives}
                        >
                            <RefreshCw size={18} />
                            {t('common.refresh')}
                        </button>
                        {canAdd && !periodIsClosed && objectives.length > 0 && (
                            <button
                                className="btn btn-secondary"
                                onClick={openCarryOverModal}
                                title={t('companyOkrs.carryOverTooltip')}
                            >
                                <CalendarArrowUp size={18} />
                                {t('companyOkrs.carryOver')}
                            </button>
                        )}
                        {canAdd && !periodIsClosed && (
                            <button
                                className="btn btn-primary"
                                onClick={() => setIsAddModalOpen(true)}
                            >
                                <Plus size={18} />
                                {t('companyOkrs.addObjective')}
                            </button>
                        )}
                    </div>
                </div>
                <p className="page-subtitle">
                    {periodIsClosed
                        ? t('companyOkrs.subtitleClosed', { period: selectedPeriod?.name })
                        : t('companyOkrs.subtitle')}
                </p>
            </div>

            {/* Stats Summary */}
            <div className="okr-stats-bar">
                <div className="stat-item">
                    <Target size={20} />
                    <span className="stat-value">{objectives.length}</span>
                    <span className="stat-label">{t('companyOkrs.statObjectives')}</span>
                </div>
                <div className="stat-divider"></div>
                <div className="stat-item">
                    <TrendingUp size={20} />
                    <span className="stat-value">{calculateWeightedProgress()}%</span>
                    <span className="stat-label">{t('companyOkrs.statAvgProgress')}</span>
                </div>
                <div className="stat-divider"></div>
                <div className="stat-item progress-stat">
                    <span className="stat-label">{t('companyOkrs.statOverall')}</span>
                    <div className="stat-progress">
                        <ProgressBar value={calculateWeightedProgress()} size="sm" />
                    </div>
                </div>
            </div>

            {/* Carry Over Modal */}
            {isCarryOverModalOpen && (
                <div className="modal-overlay" onClick={() => setIsCarryOverModalOpen(false)}>
                    <div className="modal-content modal-sm" onClick={(e) => e.stopPropagation()}>
                        <div className="modal-header">
                            <h2>{t('companyOkrs.carryOver')}</h2>
                            <button
                                className="btn btn-ghost btn-icon"
                                onClick={() => setIsCarryOverModalOpen(false)}
                            >
                                <X size={20} />
                            </button>
                        </div>
                        <form noValidate onSubmit={(e) => guard(e, handleCarryOver)}>
                            <div className="modal-body">
                                <p className="form-hint">
                                    {t('companyOkrs.carryOverHint', { period: selectedPeriod?.name ?? '' })}
                                </p>
                                <div className="form-group">
                                    <label className="form-label">{t('companyOkrs.copyInto')}</label>
                                    <select
                                        className="form-input"
                                        value={carryOverTargetId}
                                        onChange={(e) => setCarryOverTargetId(e.target.value)}
                                        required
                                    >
                                        <option value="">{t('companyOkrs.selectPeriod')}</option>
                                        {periods
                                            .filter((p) => p.id !== selectedPeriodId && !p.isClosed)
                                            .map((period) => (
                                                <option key={period.id} value={period.id}>
                                                    {period.name}
                                                    {period.isCurrent ? ` (${t('topBar.current')})` : ''}
                                                </option>
                                            ))}
                                    </select>
                                </div>
                                {carryOverSummary && carryOverSummary.copiedCount === 0 && (
                                    <p className="form-hint">
                                        {t('companyOkrs.nothingToCopy', {
                                            count: carryOverSummary.skippedCount
                                        })}
                                    </p>
                                )}
                            </div>
                            <div className="modal-footer">
                                <button
                                    type="button"
                                    className="btn btn-secondary"
                                    onClick={() => setIsCarryOverModalOpen(false)}
                                >
                                    {t('common.cancel')}
                                </button>
                                <button
                                    type="submit"
                                    className="btn btn-primary"
                                    disabled={carryingOver || !carryOverTargetId}
                                >
                                    {carryingOver ? t('companyOkrs.copying') : t('companyOkrs.carryOver')}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}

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
                                        <span className="meta-item">
                                            {t('companyOkrs.weightLabel', { weight: objective.weight })}
                                        </span>
                                        <span className="meta-item">
                                            {t('companyOkrs.totalWeightLabel', { total: objective.totalWeight || 0 })}
                                        </span>
                                    </div>
                                </div>
                                {/* Admin aksiyonları */}
                                {canDelete && (
                                    <div className="card-actions" onClick={(e) => e.stopPropagation()}>
                                        <button
                                            className="btn btn-ghost btn-icon btn-sm"
                                            onClick={() => handleDeleteObjective(objective.id)}
                                            title={t('common.delete')}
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
                                            <span className="derived-hint">{t('companyOkrs.fromDepartmentOkrs')}</span>
                                        )}
                                        {canEdit && !objective.isProgressDerived && (
                                            <button
                                                className="edit-progress-btn"
                                                onClick={(e) => {
                                                    e.stopPropagation();
                                                    handleProgressEdit(objective);
                                                }}
                                                title={t('companyOkrs.editProgress')}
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
                        <h3>{t('companyOkrs.emptyTitle')}</h3>
                        <p>{t('companyOkrs.emptyBody')}</p>
                        {canAdd && !periodIsClosed && (
                            <button
                                className="btn btn-primary"
                                onClick={() => setIsAddModalOpen(true)}
                            >
                                <Plus size={18} />
                                {t('companyOkrs.addObjective')}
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
                                    <span className="detail-label">{t('common.weight')}</span>
                                    <span className="detail-value">{selectedObjective.weight}</span>
                                </div>
                                <div className="detail-stat">
                                    <span className="detail-label">{t('common.progress')}</span>
                                    <span className="detail-value">{selectedObjective.progress || 0}%</span>
                                </div>
                                <div className="detail-stat">
                                    <span className="detail-label">{t('companyOkrs.created')}</span>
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
                                    <h4>{t('companyOkrs.linkedObjectives')}</h4>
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
                            <h2>{t('companyOkrs.addTitle')}</h2>
                            <button
                                className="btn btn-ghost btn-icon"
                                onClick={() => setIsAddModalOpen(false)}
                            >
                                <X size={20} />
                            </button>
                        </div>
                        <form noValidate onSubmit={(e) => guard(e, handleAddObjective)}>
                            <div className="modal-body">
                                <div className="form-group">
                                    <label className="form-label">{t('common.title')}</label>
                                    <input
                                        type="text"
                                        className="form-input"
                                        placeholder={t('companyOkrs.titlePlaceholder')}
                                        value={newObjective.title}
                                        onChange={(e) => setNewObjective({ ...newObjective, title: e.target.value })}
                                        required
                                    />
                                </div>
                                <div className="form-group">
                                    <label className="form-label">{t('common.weight')}</label>
                                    <input
                                        type="number"
                                        className="form-input"
                                        placeholder={t('companyOkrs.weightPlaceholder')}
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
                                    {t('common.cancel')}
                                </button>
                                <button
                                    type="submit"
                                    className="btn btn-primary"
                                    disabled={submitting}
                                >
                                    {submitting ? t('common.creating') : t('companyOkrs.createObjective')}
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
