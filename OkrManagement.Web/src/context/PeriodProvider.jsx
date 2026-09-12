/**
 * Period Context
 *
 * One selected OKR cycle for the whole application. Every OKR view reads it and
 * asks the API for that cycle, so switching quarters is a single choice rather
 * than a filter repeated on each page.
 */

import { useState, useEffect, useCallback } from 'react';
import { periodService } from '../services';
import { PeriodContext } from './periodContext';
import { useFeedback } from './useFeedback';
import { useI18n } from './useI18n';

export const PeriodProvider = ({ children }) => {
    const [periods, setPeriods] = useState([]);
    const [selectedPeriodId, setSelectedPeriodId] = useState(null);
    const [loading, setLoading] = useState(true);
    const { notifyError } = useFeedback();
    const { t } = useI18n();

    const loadPeriods = useCallback(async () => {
        setLoading(true);
        try {
            const all = await periodService.getAll();
            setPeriods(all);

            // Open on the cycle the organization is actually running, unless the
            // user already picked another one this session.
            setSelectedPeriodId((current) => {
                if (current && all.some((p) => p.id === current)) {
                    return current;
                }
                return all.find((p) => p.isCurrent)?.id ?? all[0]?.id ?? null;
            });
        } catch (err) {
            console.error('Error loading periods:', err);

            // Every page reads the selected period, so an empty picker with no
            // word about it looks like an application with no periods at all.
            setPeriods([]);
            notifyError(t('topBar.periodsFailed'));
        } finally {
            setLoading(false);
        }
    }, [notifyError, t]);

    useEffect(() => {
        loadPeriods();
    }, [loadPeriods]);

    const value = {
        periods,
        selectedPeriodId,
        selectedPeriod: periods.find((p) => p.id === selectedPeriodId) ?? null,
        selectPeriod: setSelectedPeriodId,
        refreshPeriods: loadPeriods,
        loading
    };

    return <PeriodContext.Provider value={value}>{children}</PeriodContext.Provider>;
};
