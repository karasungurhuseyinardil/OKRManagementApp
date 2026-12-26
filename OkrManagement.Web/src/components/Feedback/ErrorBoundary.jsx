import { Component } from 'react';
import { I18nContext } from '../../context/i18nContext';

/**
 * Catches what breaks while drawing, so one failing page does not leave a blank
 * window. Reloading is the way out: it also covers a page file that is gone
 * because a new version was published while the app was open.
 */
class ErrorBoundary extends Component {
    static contextType = I18nContext;

    state = { failed: false };

    static getDerivedStateFromError() {
        return { failed: true };
    }

    componentDidCatch(error, info) {
        console.error('A page failed to draw:', error, info.componentStack);
    }

    render() {
        if (!this.state.failed) {
            return this.props.children;
        }

        const { t } = this.context;
        return (
            <div className="error-screen" role="alert">
                <h2>{t('errorBoundary.title')}</h2>
                <p>{t('errorBoundary.text')}</p>
                <button className="btn btn-primary" onClick={() => window.location.reload()}>
                    {t('errorBoundary.reload')}
                </button>
            </div>
        );
    }
}

export default ErrorBoundary;
