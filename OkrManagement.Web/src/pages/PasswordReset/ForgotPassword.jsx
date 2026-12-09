/**
 * Forgot Password Page
 *
 * Asks for an e-mail address and sends a reset link to it. The answer is the
 * same whether or not the address is registered.
 */

import { useState } from 'react';
import { Link } from 'react-router-dom';
import { Mail, AlertCircle, CheckCircle2, ArrowLeft } from 'lucide-react';
import { authService } from '../../services/authService';
import { useI18n } from '../../context/useI18n';
import { findInvalidField } from '../../components/Feedback/formValidity';
import AuthCard from './AuthCard';

const ForgotPassword = () => {
    const { t } = useI18n();
    const [email, setEmail] = useState('');
    const [error, setError] = useState(null);
    const [sent, setSent] = useState(false);
    const [isLoading, setIsLoading] = useState(false);

    const handleSubmit = async (e) => {
        e.preventDefault();

        const problem = findInvalidField(e.currentTarget);
        if (problem) {
            setError({ message: problem.key, params: problem.params });
            return;
        }

        setError(null);
        setIsLoading(true);

        try {
            const result = await authService.requestPasswordReset(email.trim());
            if (result.success) {
                setSent(true);
            } else {
                setError({ message: result.message || 'login.unexpectedError' });
            }
        } finally {
            setIsLoading(false);
        }
    };

    return (
        <AuthCard title={t('passwordReset.forgotTitle')} subtitle={sent ? null : t('passwordReset.forgotSubtitle')}>
            {sent ? (
                <div className="login-form">
                    <div className="login-success animate-fadeIn">
                        <CheckCircle2 size={18} />
                        <span>{t('passwordReset.sent')}</span>
                    </div>
                </div>
            ) : (
                <form noValidate onSubmit={handleSubmit} className="login-form">
                    {error && (
                        <div className="login-error animate-fadeIn">
                            <AlertCircle size={18} />
                            <span>{t(error.message, error.params)}</span>
                        </div>
                    )}

                    <div className="form-group">
                        <label className="form-label" htmlFor="email">{t('login.email')}</label>
                        <div className="input-with-icon">
                            <Mail size={18} className="input-icon" />
                            <input
                                type="email"
                                id="email"
                                className="form-input"
                                placeholder="you@company.com"
                                value={email}
                                onChange={(e) => setEmail(e.target.value)}
                                required
                                disabled={isLoading}
                                autoComplete="email"
                            />
                        </div>
                    </div>

                    <button type="submit" className="btn btn-primary btn-lg w-full login-btn" disabled={isLoading}>
                        {isLoading ? t('passwordReset.sending') : t('passwordReset.send')}
                    </button>
                </form>
            )}

            <div className="login-footer">
                <Link to="/login" className="login-link">
                    <ArrowLeft size={14} style={{ verticalAlign: 'middle', marginRight: 4 }} />
                    {t('passwordReset.backToLogin')}
                </Link>
            </div>
        </AuthCard>
    );
};

export default ForgotPassword;
