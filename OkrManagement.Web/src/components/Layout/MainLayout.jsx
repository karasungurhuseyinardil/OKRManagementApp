/**
 * Main Layout Component
 * 
 * Provides consistent layout structure with sidebar
 */

import { Outlet } from 'react-router-dom';
import Sidebar from './Sidebar';
import PeriodPicker from './PeriodPicker';
import CompanyPicker from './CompanyPicker';
import LanguagePicker from './LanguagePicker';
import NotificationBell from './NotificationBell';
import './MainLayout.css';

const MainLayout = () => {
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
                    <Outlet />
                </div>
            </main>
        </div>
    );
};

export default MainLayout;
