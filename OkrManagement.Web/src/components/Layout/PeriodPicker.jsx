/**
 * Period Picker
 *
 * Sits in the top bar. Choosing a cycle re-reads every OKR view against it.
 */

import { CalendarRange } from 'lucide-react';
import { usePeriod } from '../../context/usePeriod';
import { useI18n } from '../../context/useI18n';
import './PeriodPicker.css';

const PeriodPicker = () => {
    const { periods, selectedPeriodId, selectPeriod, loading } = usePeriod();
    const { t } = useI18n();

    if (loading || periods.length === 0) {
        return null;
    }

    return (
        <label className="period-picker">
            <CalendarRange size={16} />
            <span className="period-picker-label">{t('topBar.period')}</span>
            <select
                className="period-picker-select"
                value={selectedPeriodId ?? ''}
                onChange={(e) => selectPeriod(Number(e.target.value))}
            >
                {periods.map((period) => (
                    <option key={period.id} value={period.id}>
                        {period.name}
                        {period.isCurrent
                            ? ` (${t('topBar.current')})`
                            : period.isClosed ? ` (${t('topBar.closed')})` : ''}
                    </option>
                ))}
            </select>
        </label>
    );
};

export default PeriodPicker;
