/**
 * Main Layout Component
 * 
 * Provides consistent layout structure with sidebar
 */

import { Suspense } from 'react';
import { Outlet, useLocation } from 'react-router-dom';
import ErrorBoundary from '../Feedback/ErrorBoundary';
import Sidebar from './Sidebar';
import PeriodPicker from './PeriodPicker';
import CompanyPicker from './CompanyPicker';
import LanguagePicker from './LanguagePicker';
import NotificationBell from './NotificationBell';
import './MainLayout.css';

const MainLayout = () => {
    const { pathname } = useLocation();

    return (
        <div className="main-layout">
            <Sidebar />
            <main className="main-content">
                <div className="top-bar">
                    <CompanyPicker />
                    <PeriodPicker />
                    <LanguagePicker />
                    <NotificationBell />
                </div>
                <div className="content-wrapper">
                    {/* Keyed by page: going elsewhere leaves a broken page behind. */}
                    <ErrorBoundary key={pathname}>
                        <Suspense fallback={<div className="loader-container"><div className="loader" /></div>}>
                            <Outlet />
                        </Suspense>
                    </ErrorBoundary>
                </div>
            </main>
        </div>
    );
};

export default MainLayout;
