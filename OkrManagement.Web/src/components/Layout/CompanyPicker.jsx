/**
 * Company Picker
 *
 * For administrators only: everyone else always works inside their own
 * company. "All companies" shows everything; picking one narrows every screen
 * to it, and new users, departments and objectives are created there.
 */

import { useEffect, useState } from 'react';
import { Building } from 'lucide-react';
import { useAuth } from '../../context/useAuth';
import { useI18n } from '../../context/useI18n';
import { companyService } from '../../services';
import { readSelectedCompanyId, storeSelectedCompanyId } from '../../config/companyScope';
import './PeriodPicker.css';

const CompanyPicker = () => {
    const { hasRole } = useAuth();
    const { t } = useI18n();
    const isAdmin = hasRole('Admin');
    const [companies, setCompanies] = useState([]);
    const selected = readSelectedCompanyId();

    useEffect(() => {
        if (!isAdmin) return undefined;

        let cancelled = false;
        companyService.getAll()
            .then((list) => {
                if (cancelled) return;
                setCompanies(list);

                // A company that no longer exists is not a view to stay in.
                if (selected && !list.some((c) => c.id === selected)) {
                    storeSelectedCompanyId(null);
                    window.location.reload();
                }
            })
            .catch(() => {
                if (!cancelled) setCompanies([]);
            });

        return () => {
            cancelled = true;
        };
    }, [isAdmin, selected]);

    if (!isAdmin || companies.length < 2) {
        return null;
    }

    const change = (value) => {
        storeSelectedCompanyId(Number(value) || null);
        // Every screen and cached list belongs to the old company; start over.
        window.location.reload();
    };

    return (
        <label className="period-picker">
            <Building size={16} />
            <span className="period-picker-label">{t('topBar.company')}</span>
            <select
                className="period-picker-select"
                value={selected ?? ''}
                onChange={(e) => change(e.target.value)}
            >
                <option value="">{t('topBar.allCompanies')}</option>
                {companies.map((company) => (
                    <option key={company.id} value={company.id}>
                        {company.name}{company.isActive ? '' : ` (${t('topBar.inactive')})`}
                    </option>
                ))}
            </select>
        </label>
    );
};

export default CompanyPicker;
