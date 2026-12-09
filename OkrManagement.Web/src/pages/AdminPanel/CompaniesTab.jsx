/**
 * Companies tab of the admin panel - administrators only.
 *
 * Each company is a world of its own: its people, departments and OKRs are
 * invisible to the others. Switching one off stops its users signing in.
 */

import { useCallback, useEffect, useState } from 'react';
import { Building, Plus, Pencil, Check, X, ToggleLeft, ToggleRight } from 'lucide-react';
import { useFeedback } from '../../context/useFeedback';
import { useI18n } from '../../context/useI18n';
import { companyService } from '../../services';

// Created by the database migration; it holds the administrator account.
const DEFAULT_COMPANY_ID = 1;

const CompaniesTab = () => {
    const { t } = useI18n();
    const { notifySuccess, notifyError } = useFeedback();
    const [companies, setCompanies] = useState([]);
    const [loading, setLoading] = useState(true);
    const [newName, setNewName] = useState('');
    const [editing, setEditing] = useState(null);
    const [busy, setBusy] = useState(false);

    const load = useCallback(async () => {
        try {
            setCompanies(await companyService.getAll());
        } catch {
            notifyError('admin.companiesLoadFailed');
        } finally {
            setLoading(false);
        }
    }, [notifyError]);

    useEffect(() => {
        load();
    }, [load]);

    const run = async (action, successKey) => {
        setBusy(true);
        try {
            await action();
            notifySuccess(successKey);
            await load();
            return true;
        } catch (err) {
            notifyError(err.response?.data?.message || 'admin.companySaveFailed');
            return false;
        } finally {
            setBusy(false);
        }
    };

    const add = async (e) => {
        e.preventDefault();
        if (!newName.trim()) return;
        if (await run(() => companyService.create(newName.trim()), 'admin.companyAdded')) {
            setNewName('');
        }
    };

    const saveName = async () => {
        if (!editing?.name.trim()) return;
        if (await run(() => companyService.update(editing.id, { name: editing.name.trim() }), 'admin.companyUpdated')) {
            setEditing(null);
        }
    };

    const toggle = (company) =>
        run(() => companyService.update(company.id, { isActive: !company.isActive }), 'admin.companyUpdated');

    return (
        <div className="admin-section">
            <div className="section-header">
                <h3>{t('admin.companyManagement')}</h3>
                <form className="section-header-actions" onSubmit={add}>
                    <input
                        type="text"
                        className="form-input"
                        placeholder={t('admin.companyNamePlaceholder')}
                        value={newName}
                        maxLength={150}
                        onChange={(e) => setNewName(e.target.value)}
                    />
                    <button type="submit" className="btn btn-primary" disabled={busy || !newName.trim()}>
                        <Plus size={18} />
                        {t('admin.addCompany')}
                    </button>
                </form>
            </div>
            <p className="section-hint">{t('admin.companiesHint')}</p>

            {loading ? (
                <div className="loader-container"><div className="loader"></div></div>
            ) : (
                <div className="users-table-container">
                    <table className="admin-table">
                        <thead>
                            <tr>
                                <th>{t('admin.colId')}</th>
                                <th>{t('admin.colName')}</th>
                                <th>{t('admin.colUsers')}</th>
                                <th>{t('admin.colDepartments')}</th>
                                <th>{t('admin.colStatus')}</th>
                                <th>{t('admin.colActions')}</th>
                            </tr>
                        </thead>
                        <tbody>
                            {companies.map((company) => (
                                <tr key={company.id} className={!company.isActive ? 'user-inactive-row' : ''}>
                                    <td>{company.id}</td>
                                    <td>
                                        {editing?.id === company.id ? (
                                            <input
                                                type="text"
                                                className="form-input"
                                                value={editing.name}
                                                maxLength={150}
                                                autoFocus
                                                onChange={(e) => setEditing({ ...editing, name: e.target.value })}
                                                onKeyDown={(e) => {
                                                    if (e.key === 'Enter') saveName();
                                                    if (e.key === 'Escape') setEditing(null);
                                                }}
                                            />
                                        ) : (
                                            <span className="company-name">
                                                <Building size={16} />
                                                {company.name}
                                            </span>
                                        )}
                                    </td>
                                    <td>{company.userCount}</td>
                                    <td>{company.departmentCount}</td>
                                    <td>
                                        <span className={`status-badge ${company.isActive ? 'active' : 'inactive'}`}>
                                            {company.isActive ? t('admin.active') : t('admin.inactive')}
                                        </span>
                                    </td>
                                    <td>
                                        <div className="admin-user-actions">
                                            {editing?.id === company.id ? (
                                                <>
                                                    <button className="btn btn-sm btn-ghost" onClick={saveName} disabled={busy} title={t('common.save')}>
                                                        <Check size={18} />
                                                    </button>
                                                    <button className="btn btn-sm btn-ghost" onClick={() => setEditing(null)} title={t('common.cancel')}>
                                                        <X size={18} />
                                                    </button>
                                                </>
                                            ) : (
                                                <button
                                                    className="btn btn-sm btn-ghost"
                                                    onClick={() => setEditing({ id: company.id, name: company.name })}
                                                    title={t('common.edit')}
                                                >
                                                    <Pencil size={18} />
                                                </button>
                                            )}
                                            <button
                                                className="btn btn-sm btn-ghost"
                                                onClick={() => toggle(company)}
                                                disabled={busy || company.id === DEFAULT_COMPANY_ID}
                                                title={company.isActive ? t('admin.deactivate') : t('admin.activate')}
                                            >
                                                {company.isActive ? <ToggleRight size={18} /> : <ToggleLeft size={18} />}
                                            </button>
                                        </div>
                                    </td>
                                </tr>
                            ))}
                        </tbody>
                    </table>
                </div>
            )}
        </div>
    );
};

export default CompaniesTab;
