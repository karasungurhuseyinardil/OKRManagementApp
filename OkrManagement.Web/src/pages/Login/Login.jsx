/**
 * Login Page
 * 
 * Modern login page with glassmorphism design
 */

import { useEffect, useState } from 'react';
import { useNavigate, useLocation, Link } from 'react-router-dom';
import { useAuth } from '../../context/useAuth';
import { useI18n } from '../../context/useI18n';
import { Target, Mail, Lock, ArrowRight, AlertCircle, Sparkles, Users, User } from 'lucide-react';
import { authService } from '../../services';
import LanguagePicker from '../../components/Layout/LanguagePicker';
import { findInvalidField } from '../../components/Feedback/formValidity';
import './Login.css';

const Login = () => {
    const [email, setEmail] = useState('');
    const [password, setPassword] = useState('');
    // A message key and its values, or a sentence the API worded - worded at
    // render, so switching the language re-words a refusal already on screen.
    const [error, setError] = useState(null);
    const [isLoading, setIsLoading] = useState(false);

    const [demoAvailable, setDemoAvailable] = useState(false);

    const { login, demoLogin } = useAuth();
    const { t } = useI18n();
    const navigate = useNavigate();
    const location = useLocation();

    // Get the page they were trying to visit
    const from = location.state?.from?.pathname || '/dashboard';

    useEffect(() => {
        let current = true;
        authService.isDemoAvailable().then((available) => current && setDemoAvailable(available));
        return () => { current = false; };
    }, []);

    const handleSubmit = async (e) => {
        e.preventDefault();

        const problem = findInvalidField(e.currentTarget);
        if (problem) {
            setError({ message: problem.key, params: problem.params });
            return;
        }

        await signIn(() => login(email, password));
    };

    const signIn = async (request) => {
        setError(null);
        setIsLoading(true);

        try {
            const result = await request();

            if (result.success) {
                // Redirect to the page they were trying to visit
                navigate(from, { replace: true });
            } else {
                // The API words its own refusals; this is for when it said nothing.
                setError({ message: result.message || 'login.failed' });
            }
        } catch {
            setError({ message: 'login.unexpectedError' });
        } finally {
            setIsLoading(false);
        }
    };

    return (
        <div className="login-page">
            {/* Animated Background */}
            <div className="login-bg">
                <div className="bg-gradient"></div>
                <div className="bg-grid"></div>
                <div className="bg-glow glow-1"></div>
                <div className="bg-glow glow-2"></div>
                <div className="bg-glow glow-3"></div>
            </div>

            {/* The first screen someone sees, so the language is chosen here too. */}
            <div className="login-language">
                <LanguagePicker />
            </div>

            <div className="login-container">
                {/* Left Side - Branding */}
                <div className="login-branding">
                    <div className="branding-content">
                        <div className="branding-logo">
                            <div className="logo-icon-large">
                                <Target size={48} />
                                <Sparkles size={20} className="logo-sparkle-large" />
                            </div>
                        </div>
                        <h1 className="branding-title">OKR Management</h1>
                        <p className="branding-subtitle">{t('login.brandSubtitle')}</p>
                        <div className="branding-features">
                            <div className="feature-item">
                                <span className="feature-icon">📊</span>
                                <span>{t('login.featureCompany')}</span>
                            </div>
                            <div className="feature-item">
                                <span className="feature-icon">👥</span>
                                <span>{t('login.featureTeam')}</span>
                            </div>
                            <div className="feature-item">
                                <span className="feature-icon">🎯</span>
                                <span>{t('login.featureKeyResults')}</span>
                            </div>
                        </div>
                    </div>
                </div>

                {/* Right Side - Login Form */}
                <div className="login-form-container">
                    <div className="login-form-card card">
                        <div className="login-header">
                            <h2 className="login-title">{t('login.welcome')}</h2>
                            <p className="login-subtitle">{t('login.subtitle')}</p>
                        </div>

                        <form noValidate onSubmit={handleSubmit} className="login-form">
                            {error && (
                                <div className="login-error animate-fadeIn">
                                    <AlertCircle size={18} />
                                    <span>{t(error.message, error.params)}</span>
                                </div>
                            )}

                            <div className="form-group">
                                <label className="form-label" htmlFor="email">
                                    {t('login.email')}
                                </label>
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

                            <div className="form-group">
                                <label className="form-label" htmlFor="password">
                                    {t('login.password')}
                                </label>
                                <div className="input-with-icon">
                                    <Lock size={18} className="input-icon" />
                                    <input
                                        type="password"
                                        id="password"
                                        className="form-input"
                                        placeholder={t('login.passwordPlaceholder')}
                                        value={password}
                                        onChange={(e) => setPassword(e.target.value)}
                                        required
                                        disabled={isLoading}
                                        autoComplete="current-password"
                                    />
                                </div>
                            </div>

                            <div className="login-forgot">
                                <Link to="/forgot-password" className="login-link">
                                    {t('login.forgotPassword')}
                                </Link>
                            </div>

                            <button
                                type="submit"
                                className="btn btn-primary btn-lg w-full login-btn"
                                disabled={isLoading}
                            >
                                {isLoading ? (
                                    <>
                                        <span className="loader" style={{ width: 20, height: 20 }}></span>
                                        {t('login.signingIn')}
                                    </>
                                ) : (
                                    <>
                                        {t('login.signIn')}
                                        <ArrowRight size={18} />
                                    </>
                                )}
                            </button>
                        </form>

                        {demoAvailable && (
                            <div className="login-demo">
                                <p className="login-demo-title">{t('login.demoTitle')}</p>
                                <div className="login-demo-buttons">
                                    <button
                                        type="button"
                                        className="btn btn-secondary"
                                        onClick={() => signIn(() => demoLogin('manager'))}
                                        disabled={isLoading}
                                    >
                                        <Users size={16} />
                                        {t('login.demoManager')}
                                    </button>
                                    <button
                                        type="button"
                                        className="btn btn-secondary"
                                        onClick={() => signIn(() => demoLogin('member'))}
                                        disabled={isLoading}
                                    >
                                        <User size={16} />
                                        {t('login.demoMember')}
                                    </button>
                                </div>
                                <p className="login-demo-note">{t('login.demoNote')}</p>
                            </div>
                        )}

                        <div className="login-footer">
                            <p className="text-muted">{t('login.footer')}</p>
                        </div>
                    </div>
                </div>
            </div>
        </div>
    );
};

export default Login;
