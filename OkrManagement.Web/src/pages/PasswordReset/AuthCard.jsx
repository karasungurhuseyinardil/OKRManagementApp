/**
 * The sign-in page's backdrop and card, for the pages that sit beside it:
 * asking for a reset link and choosing a new password.
 */

import LanguagePicker from '../../components/Layout/LanguagePicker';
import '../Login/Login.css';

const AuthCard = ({ title, subtitle, children }) => (
    <div className="login-page">
        <div className="login-bg">
            <div className="bg-gradient"></div>
            <div className="bg-grid"></div>
            <div className="bg-glow glow-1"></div>
            <div className="bg-glow glow-2"></div>
            <div className="bg-glow glow-3"></div>
        </div>

        <div className="login-language">
            <LanguagePicker />
        </div>

        <div className="login-container login-single">
            <div className="login-form-container">
                <div className="login-form-card card">
                    <div className="login-header">
                        <h2 className="login-title">{title}</h2>
                        {subtitle && <p className="login-subtitle">{subtitle}</p>}
                    </div>
                    {children}
                </div>
            </div>
        </div>
    </div>
);

export default AuthCard;
