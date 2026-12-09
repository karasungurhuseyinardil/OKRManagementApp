/**
 * Bulk user import from an Excel list.
 *
 * Download the template, fill one person per row, check it, import it. A file
 * goes in whole or not at all; when any row has a problem, every problem is
 * listed by row and column and nobody is created.
 */

import { useState } from 'react';
import { X, Download, Upload, FileSpreadsheet, CheckCircle2, AlertCircle, RefreshCw } from 'lucide-react';
import { useFeedback } from '../../context/useFeedback';
import { useI18n } from '../../context/useI18n';
import { userService } from '../../services';

const UserImportModal = ({ onClose, onImported }) => {
    const { t } = useI18n();
    const { notifyError, notifySuccess } = useFeedback();
    const [file, setFile] = useState(null);
    const [busy, setBusy] = useState(null); // 'template' | 'check' | 'import'
    const [outcome, setOutcome] = useState(null); // { ok, message, data }

    const downloadTemplate = async () => {
        setBusy('template');
        try {
            const blob = await userService.downloadImportTemplate();
            const url = URL.createObjectURL(blob);
            const link = document.createElement('a');
            link.href = url;
            link.download = t('admin.importTemplateFile');
            link.click();
            URL.revokeObjectURL(url);
        } catch {
            notifyError('admin.importTemplateFailed');
        } finally {
            setBusy(null);
        }
    };

    const send = async (dryRun) => {
        if (!file) return;
        setBusy(dryRun ? 'check' : 'import');
        try {
            const result = await userService.importUsers(file, { dryRun });
            setOutcome(result);

            if (result.ok && !dryRun) {
                notifySuccess(result.message);
                onImported?.();
            }
        } catch (err) {
            setOutcome(null);
            notifyError(err.response?.data?.message || 'admin.importFailed');
        } finally {
            setBusy(null);
        }
    };

    const pickFile = (picked) => {
        setFile(picked ?? null);
        setOutcome(null);
    };

    const errors = outcome?.data?.errors ?? [];
    const imported = outcome?.ok && !outcome.data?.dryRun;
    const checkedClean = outcome?.ok && outcome.data?.dryRun;

    return (
        <div className="modal-overlay" onClick={onClose}>
            <div className="modal-content modal-md" onClick={(e) => e.stopPropagation()}>
                <div className="modal-header">
                    <h2>{t('admin.importTitle')}</h2>
                    <button className="btn btn-ghost btn-icon" onClick={onClose}>
                        <X size={20} />
                    </button>
                </div>

                <div className="modal-body import-body">
                    <ol className="import-steps">
                        <li>
                            <span>{t('admin.importStepTemplate')}</span>
                            <button type="button" className="btn btn-secondary btn-sm" onClick={downloadTemplate} disabled={busy !== null}>
                                {busy === 'template' ? <RefreshCw size={16} className="spin" /> : <Download size={16} />}
                                {t('admin.importDownloadTemplate')}
                            </button>
                        </li>
                        <li>
                            <span>{t('admin.importStepFill')}</span>
                        </li>
                        <li>
                            <span>{t('admin.importStepUpload')}</span>
                            <label className="import-file">
                                <FileSpreadsheet size={18} />
                                <span>{file ? file.name : t('admin.importChooseFile')}</span>
                                <input
                                    type="file"
                                    accept=".xlsx,application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
                                    onChange={(e) => pickFile(e.target.files?.[0])}
                                    disabled={busy !== null || imported}
                                />
                            </label>
                        </li>
                    </ol>

                    <p className="import-note">{t('admin.importNote')}</p>

                    {outcome && errors.length > 0 && (
                        <div className="import-result import-result-error">
                            <div className="import-result-title">
                                <AlertCircle size={18} />
                                {outcome.message}
                            </div>
                            <div className="import-errors">
                                <table className="admin-table">
                                    <thead>
                                        <tr>
                                            <th>{t('admin.importColRow')}</th>
                                            <th>{t('admin.importColColumn')}</th>
                                            <th>{t('admin.importColProblem')}</th>
                                        </tr>
                                    </thead>
                                    <tbody>
                                        {errors.map((error, index) => (
                                            <tr key={index}>
                                                <td>{error.row || '-'}</td>
                                                <td>{error.column || '-'}</td>
                                                <td>{error.message}</td>
                                            </tr>
                                        ))}
                                    </tbody>
                                </table>
                            </div>
                        </div>
                    )}

                    {(checkedClean || imported) && (
                        <div className="import-result import-result-ok">
                            <div className="import-result-title">
                                <CheckCircle2 size={18} />
                                {outcome.message}
                            </div>
                        </div>
                    )}
                </div>

                <div className="modal-footer">
                    <button type="button" className="btn btn-secondary" onClick={onClose}>
                        {imported ? t('common.close') : t('common.cancel')}
                    </button>
                    {!imported && (
                        <>
                            <button type="button" className="btn btn-secondary" onClick={() => send(true)} disabled={!file || busy !== null}>
                                {busy === 'check' ? <RefreshCw size={16} className="spin" /> : <CheckCircle2 size={16} />}
                                {t('admin.importCheck')}
                            </button>
                            <button type="button" className="btn btn-primary" onClick={() => send(false)} disabled={!file || busy !== null}>
                                {busy === 'import' ? <RefreshCw size={16} className="spin" /> : <Upload size={16} />}
                                {t('admin.importRun')}
                            </button>
                        </>
                    )}
                </div>
            </div>
        </div>
    );
};

export default UserImportModal;
