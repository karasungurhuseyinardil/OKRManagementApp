/**
 * The part of a key result form that says how it is measured: as a percentage,
 * or from a starting value to a target in a unit of its own.
 */

import { useI18n } from '../../context/useI18n';
import './MeasureFields.css';

const MeasureFields = ({ value, onChange }) => {
    const { t } = useI18n();
    const set = (changes) => onChange({ ...value, ...changes });

    return (
        <div className="form-group">
            <label className="measure-toggle">
                <input
                    type="checkbox"
                    checked={value.measured}
                    onChange={(e) => set({ measured: e.target.checked })}
                />
                {t('keyResult.measureToggle')}
            </label>
            <span className="form-hint">{t('keyResult.measureHint')}</span>

            {value.measured && (
                <div className="measure-fields">
                    <label className="form-label">
                        {t('keyResult.startValue')}
                        <input
                            type="number"
                            step="any"
                            className="form-input"
                            value={value.startValue}
                            onChange={(e) => set({ startValue: e.target.value })}
                            required
                        />
                    </label>
                    <label className="form-label">
                        {t('keyResult.targetValue')}
                        <input
                            type="number"
                            step="any"
                            className="form-input"
                            value={value.targetValue}
                            onChange={(e) => set({ targetValue: e.target.value })}
                            required
                        />
                    </label>
                    <label className="form-label">
                        {t('keyResult.unit')}
                        <input
                            type="text"
                            className="form-input"
                            maxLength={20}
                            placeholder={t('keyResult.unitPlaceholder')}
                            value={value.unit}
                            onChange={(e) => set({ unit: e.target.value })}
                        />
                    </label>
                </div>
            )}
        </div>
    );
};

export default MeasureFields;
