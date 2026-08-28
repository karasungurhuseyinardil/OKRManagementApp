/**
 * Main Layout Component
 * 
 * Provides consistent layout structure with sidebar
 */

import { Outlet } from 'react-router-dom';
import Sidebar from './Sidebar';
import PeriodPicker from './PeriodPicker';
import NotificationBell from './NotificationBell';
import './MainLayout.css';

const MainLayout = () => {
    return (
        <div className="main-layout">
            <Sidebar />
            <main className="main-content">
                <div className="top-bar">
                    <PeriodPicker />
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
