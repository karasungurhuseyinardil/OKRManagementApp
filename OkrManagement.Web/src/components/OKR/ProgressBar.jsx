/**
 * Progress Bar Component
 * 
 * Visual representation of OKR progress with dynamic coloring
 */

import './ProgressBar.css';

const ProgressBar = ({
    value = 0,
    max = 100,
    size = 'md',
    showLabel = true,
    animate = true
}) => {
    // Calculate percentage
    const percentage = Math.min(Math.max((value / max) * 100, 0), 100);

    // Determine color based on progress
    const getColorClass = () => {
        if (percentage >= 70) return 'progress-success';
        if (percentage >= 40) return 'progress-warning';
        return 'progress-danger';
    };

    return (
        <div className={`progress-wrapper ${size}`}>
            <div className={`progress-bar ${getColorClass()}`}>
                <div
                    className={`progress-bar-fill ${animate ? 'animate' : ''}`}
                    style={{ width: `${percentage}%` }}
                />
            </div>
            {showLabel && (
                <span className={`progress-label ${getColorClass()}`}>
                    {percentage.toFixed(0)}%
                </span>
            )}
        </div>
    );
};

export default ProgressBar;
