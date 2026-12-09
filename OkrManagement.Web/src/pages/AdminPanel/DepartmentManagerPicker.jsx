/**
 * Chooses who runs a department: the one person who sets its objectives.
 * Searches the company's people as you type instead of listing everyone,
 * since a company may have hundreds.
 */

import { useEffect, useState } from 'react';
import { Search, X } from 'lucide-react';
import { useI18n } from '../../context/useI18n';
import { userService } from '../../services';

const DepartmentManagerPicker = ({ value, onChange }) => {
    const { t } = useI18n();
    const [query, setQuery] = useState('');
    const [results, setResults] = useState([]);
    const [searching, setSearching] = useState(false);

    useEffect(() => {
        const term = query.trim();
        if (term.length < 2) {
            setResults([]);
            return undefined;
        }

        let cancelled = false;
        const timer = setTimeout(async () => {
            setSearching(true);
            try {
                const page = await userService.getPage({ search: term, pageSize: 8 });
                if (!cancelled) setResults((page.items || []).filter(u => u.isActive !== false));
            } catch {
                if (!cancelled) setResults([]);
            } finally {
                if (!cancelled) setSearching(false);
            }
        }, 250);

        return () => {
            cancelled = true;
            clearTimeout(timer);
        };
    }, [query]);

    const choose = (user) => {
        onChange({ id: user.id, name: `${user.firstName} ${user.lastName}` });
        setQuery('');
        setResults([]);
    };

    return (
        <div className="dept-manager-picker">
            <div className="dept-manager-current">
                <span className={value ? '' : 'muted'}>
                    {value ? value.name : t('admin.departmentManagerNone')}
                </span>
                {value && (
                    <button
                        type="button"
                        className="btn btn-sm btn-ghost"
                        onClick={() => onChange(null)}
                        title={t('admin.departmentManagerClear')}
                    >
                        <X size={14} />
                        <span>{t('admin.departmentManagerClear')}</span>
                    </button>
                )}
            </div>

            <div className="dept-manager-search">
                <Search size={16} />
                <input
                    type="search"
                    className="form-input"
                    placeholder={t('admin.departmentManagerSearch')}
                    value={query}
                    onChange={(e) => setQuery(e.target.value)}
                    aria-label={t('admin.departmentManagerSearch')}
                />
            </div>

            {searching && <p className="dept-manager-hint">{t('common.loading')}</p>}
            {!searching && query.trim().length >= 2 && results.length === 0 && (
                <p className="dept-manager-hint">{t('admin.departmentManagerNoMatch')}</p>
            )}
            {results.length > 0 && (
                <ul className="dept-manager-results" role="listbox">
                    {results.map(user => (
                        <li key={user.id}>
                            <button type="button" onClick={() => choose(user)}>
                                <strong>{user.firstName} {user.lastName}</strong>
                                <span>{user.emailAddress}{user.departmentName && user.departmentName !== '-' ? ` · ${user.departmentName}` : ''}</span>
                            </button>
                        </li>
                    ))}
                </ul>
            )}

            <p className="dept-manager-hint">{t('admin.departmentManagerHint')}</p>
        </div>
    );
};

export default DepartmentManagerPicker;
