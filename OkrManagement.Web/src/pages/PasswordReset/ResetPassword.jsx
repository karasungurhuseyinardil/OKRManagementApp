/**
 * Reset Password Page
 *
 * Where the e-mailed link lands: /reset-password?token=... The token is spent
 * on the first successful save.
 */

import { useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { Lock, AlertCircle, CheckCircle2, ArrowLeft } from 'lucide-react';
import { authService } from '../../services/authService';
import { useI18n } from '../../context/useI18n';
import { findInvalidField } from '../../components/Feedback/formValidity';
import AuthCard from './AuthCard';

const ResetPassword = () => {
    const { t } = useI18n();
    const [params] = useSearchParams();
    const token = params.get('token') || '';

    const [password, setPassword] = useState('');
    const [confirm, setConfirm] = useState('');
    const [error, setError] = useState(token ? null : { message: 'passwordReset.missingToken' });
    const [done, setDone] = useState(false);
    const [isLoading, setIsLoading] = useState(false);

    const handleSubmit = async (e) => {
        e.preventDefault();

        const problem = findInvalidField(e.currentTarget);
        if (problem) {
            setError({ message: problem.key, params: problem.params });
            return;
        }
        if (password !== confirm) {
            setError({ message: 'passwordReset.mismatch' });
            return;
        }

        setError(null);
        setIsLoading(true);

        try {
            const result = await authService.resetPassword(token, password);
            if (result.success) {
                setDone(true);
            } else {
                setError({ message: result.message || 'passwordReset.failed' });
            }
        } finally {
            setIsLoading(false);
        }
    };

    if (done) {
        return (
            <AuthCard title={t('passwordReset.resetTitle')}>
                <div className="login-form">
                    <div className="login-success animate-fadeIn">
                        <CheckCircle2 size={18} />
                        <span>{t('passwordReset.done')}</span>
                    </div>
                    <Link to="/login" className="btn btn-primary btn-lg w-full login-btn">
                        {t('login.signIn')}
                    </Link>
                </div>
            </AuthCard>
        );
    }

    return (
        <AuthCard title={t('passwordReset.resetTitle')} subtitle={t('passwordReset.resetSubtitle')}>
            <form noValidate onSubmit={handleSubmit} className="login-form">
                {error && (
                    <div className="login-error animate-fadeIn">
                        <AlertCircle size={18} />
                        <span>{t(error.message, error.params)}</span>
                    </div>
                )}

                {[
                    { id: 'new-password', label: 'passwordReset.newPassword', value: password, set: setPassword },
                    { id: 'confirm-password', label: 'passwordReset.confirmPassword', value: confirm, set: setConfirm }
                ].map((field) => (
                    <div className="form-group" key={field.id}>
                        <label className="form-label" htmlFor={field.id}>{t(field.label)}</label>
                        <div className="input-with-icon">
                            <Lock size={18} className="input-icon" />
                            <input
                                type="password"
                                id={field.id}
                                className="form-input"
                                value={field.value}
                                onChange={(e) => field.set(e.target.value)}
                                required
                                minLength={8}
                                disabled={isLoading || !token}
                                autoComplete="new-password"
                            />
                        </div>
                    </div>
                ))}

                <button type="submit" className="btn btn-primary btn-lg w-full login-btn" disabled={isLoading || !token}>
                    {isLoading ? t('passwordReset.saving') : t('passwordReset.save')}
                </button>
            </form>

            <div className="login-footer">
                <Link to={token ? '/login' : '/forgot-password'} className="login-link">
                    <ArrowLeft size={14} style={{ verticalAlign: 'middle', marginRight: 4 }} />
                    {token ? t('passwordReset.backToLogin') : t('passwordReset.send')}
                </Link>
            </div>
        </AuthCard>
    );
};

export default ResetPassword;
