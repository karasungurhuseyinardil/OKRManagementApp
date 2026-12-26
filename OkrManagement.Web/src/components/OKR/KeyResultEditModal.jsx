/**
 * Key Result Edit Modal
 *
 * Changes a key result's title, target date and how it is measured - what the
 * card cannot edit in place. Progress and weight stay inline on the card.
 */

import { useState } from 'react';
import { X } from 'lucide-react';
import { keyResultService } from '../../services';
import { apiErrorMessage } from '../../services/apiError';
import MeasureFields from './MeasureFields';
import { measureChanges, toMeasureForm } from './measure';
import { useFeedback } from '../../context/useFeedback';
import { useFormGuard } from '../../context/useFormGuard';
import { useI18n } from '../../context/useI18n';

const toDateInput = (value) => (value ? value.slice(0, 10) : '');

const KeyResultEditModal = ({ keyResult, onClose, onSaved }) => {
    const [title, setTitle] = useState(keyResult.title);
    const [targetDate, setTargetDate] = useState(toDateInput(keyResult.targetDate));
    const [measure, setMeasure] = useState(() => toMeasureForm(keyResult));
    const [saving, setSaving] = useState(false);
    const [error, setError] = useState(null);
    const { notifyError } = useFeedback();
    const guard = useFormGuard();
    const { t } = useI18n();

    const handleSubmit = async (e) => {
        e.preventDefault();

        // The update is partial: only what changed is sent, so an old target
        // date that is already past does not get re-validated on a rename.
        const changes = measureChanges(keyResult, measure);
        if (title.trim() && title.trim() !== keyResult.title) {
            changes.title = title.trim();
        }
        if (targetDate && targetDate !== toDateInput(keyResult.targetDate)) {
            changes.targetDate = targetDate;
        }

        if (Object.keys(changes).length === 0) {
            onClose();
            return;
        }

        setSaving(true);
        setError(null);

        try {
            await keyResultService.update(keyResult.id, changes);
            await onSaved();
        } catch (err) {
            console.error('Error updating key result:', err);
            const message = apiErrorMessage(err) || t('keyResult.saveFailed');

            // Shown where it happened, and kept in the notification box.
            setError(message);
            notifyError(message);
        } finally {
            setSaving(false);
        }
    };

    return (
        <div className="modal-overlay" onClick={onClose}>
            <div className="modal-content modal-sm" onClick={(e) => e.stopPropagation()}>
                <div className="modal-header">
                    <h2>{t('keyResult.editTitle')}</h2>
                    <button className="btn btn-ghost btn-icon" onClick={onClose}>
                        <X size={20} />
                    </button>
                </div>
                <form noValidate onSubmit={(e) => guard(e, handleSubmit)}>
                    <div className="modal-body">
                        <div className="form-group">
                            <label className="form-label">{t('common.title')}</label>
                            <input
                                type="text"
                                className="form-input"
                                value={title}
                                onChange={(e) => setTitle(e.target.value)}
                                required
                            />
                        </div>
                        <div className="form-group">
                            <label className="form-label">{t('common.targetDate')}</label>
                            <input
                                type="date"
                                className="form-input"
                                value={targetDate}
                                onChange={(e) => setTargetDate(e.target.value)}
                                required
                            />
                        </div>
                        <MeasureFields value={measure} onChange={setMeasure} />
                        {error && <p className="form-hint">{error}</p>}
                    </div>
                    <div className="modal-footer">
                        <button type="button" className="btn btn-secondary" onClick={onClose}>
                            {t('common.cancel')}
                        </button>
                        <button
                            type="submit"
                            className="btn btn-primary"
                            disabled={saving || !title.trim()}
                        >
                            {saving ? t('common.saving') : t('common.save')}
                        </button>
                    </div>
                </form>
            </div>
        </div>
    );
};

export default KeyResultEditModal;
