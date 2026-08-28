import { useContext } from 'react';
import { PeriodContext } from './periodContext';

/**
 * The selected OKR cycle.
 *
 * @returns {{
 *   periods: Array<{id: number, name: string, startDate: string, endDate: string, isCurrent: boolean}>,
 *   selectedPeriodId: number|null,
 *   selectedPeriod: object|null,
 *   selectPeriod: (id: number) => void,
 *   refreshPeriods: () => Promise<void>,
 *   loading: boolean
 * }}
 */
export const usePeriod = () => {
    const context = useContext(PeriodContext);

    if (!context) {
        throw new Error('usePeriod must be used within a PeriodProvider');
    }

    return context;
};
