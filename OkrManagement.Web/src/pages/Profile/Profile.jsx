/**
 * Profile Page
 *
 * The account of whoever is signed in. Changing the password revokes every
 * token issued to them, so the page signs them out afterwards.
 */

import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useAuth } from '../../context/useAuth';
import { authService } from '../../services';
import {
    UserCog,
    AlertCircle,
    CheckCircle2,
    X,
    KeyRound
} from 'lucide-react';
import './Profile.css';

const Profile = () => {
    const { getUserName, getUserEmail, logout, mustChangePassword } = useAuth();
    const navigate = useNavigate();

    const [form, setForm] = useState({ currentPassword: '', newPassword: '', confirmPassword: '' });
    const [submitting, setSubmitting] = useState(false);
    const [error, setError] = useState(null);
    const [success, setSuccess] = useState(null);

    const handleSubmit = async (e) => {
        e.preventDefault();
        setError(null);
        setSuccess(null);

        if (form.newPassword !== form.confirmPassword) {
            setError('New passwords do not match.');
            return;
        }

        setSubmitting(true);
        const result = await authService.changePassword(form.currentPassword, form.newPassword);
        setSubmitting(false);

        if (!result.success) {
            setError(result.message);
            return;
        }

        setForm({ currentPassword: '', newPassword: '', confirmPassword: '' });
        setSuccess(`${result.message} Signing you out...`);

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
                        Profile
                    </h1>
                </div>
                <p className="page-subtitle">Your account details and password</p>
            </div>

            {mustChangePassword() && (
                <div className="notice-message">
                    <AlertCircle size={20} />
                    <span>
                        Hesabınız yönetici tarafından verilen geçici bir şifrede. Devam
                        edebilmek için yeni bir şifre belirleyin.
                    </span>
                </div>
            )}

            <div className="profile-identity card">
                <div className="profile-field">
                    <span className="profile-label">Name</span>
                    <span className="profile-value">{getUserName() || 'User'}</span>
                </div>
                <div className="profile-field">
                    <span className="profile-label">E-mail</span>
                    <span className="profile-value">{getUserEmail() || '-'}</span>
                </div>
            </div>

            <div className="profile-password card">
                <div className="card-header">
                    <h2>
                        <KeyRound size={20} />
                        Change Password
                    </h2>
                </div>

                {error && (
                    <div className="error-message">
                        <AlertCircle size={20} />
                        <span>{error}</span>
                        <button className="btn btn-sm btn-ghost" onClick={() => setError(null)}>
                            <X size={16} />
                        </button>
                    </div>
                )}

                {success && (
                    <div className="success-message">
                        <CheckCircle2 size={20} />
                        <span>{success}</span>
                    </div>
                )}

                <form onSubmit={handleSubmit}>
                    <div className="card-body">
                        <div className="form-group">
                            <label className="form-label">Current Password</label>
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
                            <label className="form-label">New Password</label>
                            <input
                                type="password"
                                className="form-input"
                                value={form.newPassword}
                                onChange={(e) => setForm({ ...form, newPassword: e.target.value })}
                                autoComplete="new-password"
                                minLength={8}
                                required
                            />
                            <span className="form-hint">At least 8 characters.</span>
                        </div>
                        <div className="form-group">
                            <label className="form-label">Confirm New Password</label>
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
                            {submitting ? 'Saving...' : 'Change Password'}
                        </button>
                    </div>
                </form>
            </div>
        </div>
    );
};

export default Profile;
