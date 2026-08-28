/**
 * Main Layout Component
 * 
 * Provides consistent layout structure with sidebar
 */

import { Outlet } from 'react-router-dom';
import Sidebar from './Sidebar';
import PeriodPicker from './PeriodPicker';
import './MainLayout.css';

const MainLayout = () => {
    return (
        <div className="main-layout">
            <Sidebar />
            <main className="main-content">
                <div className="top-bar">
                    <PeriodPicker />
                </div>
                <div className="content-wrapper">
                    <Outlet />
                </div>
            </main>
        </div>
    );
};

export default MainLayout;
