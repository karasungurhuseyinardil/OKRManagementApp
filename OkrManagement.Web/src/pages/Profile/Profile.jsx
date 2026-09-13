/**
 * Profile Page
 *
 * The account of whoever is signed in. Changing the password revokes every
 * token issued to them, so the page signs them out afterwards.
 */

import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useAuth } from '../../context/useAuth';
import { useFeedback } from '../../context/useFeedback';
import { useFormGuard } from '../../context/useFormGuard';
import { useI18n } from '../../context/useI18n';
import { authService } from '../../services';
import {
    UserCog,
    AlertCircle,
    KeyRound
} from 'lucide-react';
import './Profile.css';

const Profile = () => {
    const { getUserName, getUserEmail, logout, mustChangePassword } = useAuth();
    const navigate = useNavigate();

    const [form, setForm] = useState({ currentPassword: '', newPassword: '', confirmPassword: '' });
    const [submitting, setSubmitting] = useState(false);
    const { notifyError, notifySuccess } = useFeedback();
    const guard = useFormGuard();
    const { t } = useI18n();

    const handleSubmit = async (e) => {
        e.preventDefault();

        if (form.newPassword !== form.confirmPassword) {
            notifyError('profile.mismatch');
            return;
        }

        setSubmitting(true);
        const result = await authService.changePassword(form.currentPassword, form.newPassword);
        setSubmitting(false);

        if (!result.success) {
            notifyError(result.message || 'profile.passwordChangeFailed');
            return;
        }

        setForm({ currentPassword: '', newPassword: '', confirmPassword: '' });
        // The API's own sentence when it said something, our own wording when
        // it did not - either way the box keeps what it can word later.
        if (result.message) {
            notifySuccess('profile.signingOut', { message: result.message });
        } else {
            notifySuccess('profile.signedOutAfterChange');
        }

        // The token this request was made with is no longer valid.
        setTimeout(() => {
            logout();
            navigate('/login');
        }, 1500);
    };

    return (
        <div className="profile-page animate-fadeIn">
            {/* Page Header */}
            <div className="page-header">
                <div className="page-title-row">
                    <h1 className="page-title">
                        <UserCog size={32} className="title-icon" />
                        {t('profile.title')}
                    </h1>
                </div>
                <p className="page-subtitle">{t('profile.subtitle')}</p>
            </div>

            {mustChangePassword() && (
                <div className="notice-message">
                    <AlertCircle size={20} />
                    <span>{t('profile.temporaryNotice')}</span>
                </div>
            )}

            <div className="profile-identity card">
                <div className="profile-field">
                    <span className="profile-label">{t('profile.name')}</span>
                    <span className="profile-value">{getUserName() || t('common.someone')}</span>
                </div>
                <div className="profile-field">
                    <span className="profile-label">{t('profile.email')}</span>
                    <span className="profile-value">{getUserEmail() || '-'}</span>
                </div>
            </div>

            <div className="profile-password card">
                <div className="card-header">
                    <h2>
                        <KeyRound size={20} />
                        {t('profile.changePassword')}
                    </h2>
                </div>

                <form noValidate onSubmit={(e) => guard(e, handleSubmit)}>
                    <div className="card-body">
                        <div className="form-group">
                            <label className="form-label">{t('profile.currentPassword')}</label>
                            <input
                                type="password"
                                className="form-input"
                                value={form.currentPassword}
                                onChange={(e) => setForm({ ...form, currentPassword: e.target.value })}
                                autoComplete="current-password"
                                required
                            />
                        </div>
                        <div className="form-group">
                            <label className="form-label">{t('profile.newPassword')}</label>
                            <input
                                type="password"
                                className="form-input"
                                value={form.newPassword}
                                onChange={(e) => setForm({ ...form, newPassword: e.target.value })}
                                autoComplete="new-password"
                                minLength={8}
                                required
                            />
                            <span className="form-hint">{t('profile.hint')}</span>
                        </div>
                        <div className="form-group">
                            <label className="form-label">{t('profile.confirmPassword')}</label>
                            <input
                                type="password"
                                className="form-input"
                                value={form.confirmPassword}
                                onChange={(e) => setForm({ ...form, confirmPassword: e.target.value })}
                                autoComplete="new-password"
                                minLength={8}
                                required
                            />
                        </div>
                        <p className="form-hint">
                            Changing your password signs out every device you are signed in on.
                        </p>
                    </div>
                    <div className="card-footer">
                        <button type="submit" className="btn btn-primary" disabled={submitting}>
                            {submitting ? t('common.saving') : t('profile.changePassword')}
                        </button>
                    </div>
                </form>
            </div>
        </div>
    );
};

export default Profile;
