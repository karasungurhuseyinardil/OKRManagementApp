/**
 * Colours for the dashboard charts.
 *
 * The app is dark only, so these are the dark-surface steps of the reference
 * data-viz palette, checked against the card surface (#15152c):
 * - Health uses the status steps. Each one always ships with its icon and its
 *   label, so the colour never carries the meaning alone.
 * - The trend has one measured series (blue) and a reference line (gray,
 *   dashed), so the two differ in dash as well as hue.
 * - Progress in the heatmap is a magnitude: one hue, dark near the surface for
 *   little, light for a lot.
 */

import { CheckCircle2, CircleCheck, TriangleAlert, OctagonAlert, Ban } from 'lucide-react';

export const CHART_COLORS = {
    actual: '#338ced',
    expected: '#9c9c9c',
    bar: '#338ced',
    grid: 'rgba(255, 255, 255, 0.08)',
    axis: 'rgba(255, 255, 255, 0.5)',
    baseline: '#474747'
};

/** Fixed order: the segmented bar and every legend list them like this. */
export const HEALTH_ORDER = ['completed', 'onTrack', 'atRisk', 'offTrack', 'cancelled'];

export const HEALTH_STYLES = {
    completed: { color: '#338ced', icon: CheckCircle2 },
    onTrack: { color: '#0aac23', icon: CircleCheck },
    atRisk: { color: '#fbb315', icon: TriangleAlert },
    offTrack: { color: '#dc3c3d', icon: OctagonAlert },
    cancelled: { color: '#6b6b80', icon: Ban }
};

/** Sequential blue, five bins; ink is the text colour that reads on each. */
const PROGRESS_BINS = [
    { below: 20, fill: '#0e3d7e', ink: '#efefef' },
    { below: 40, fill: '#1b64be', ink: '#efefef' },
    { below: 60, fill: '#2370cd', ink: '#efefef' },
    { below: 80, fill: '#519ced', ink: '#0b0b0b' },
    { below: Infinity, fill: '#9dc8f7', ink: '#0b0b0b' }
];

export const progressFill = (value) =>
    PROGRESS_BINS.find((bin) => (value ?? 0) < bin.below);

export const PROGRESS_SCALE = PROGRESS_BINS.map((bin, index) => ({
    ...bin,
    from: index === 0 ? 0 : PROGRESS_BINS[index - 1].below,
    to: Number.isFinite(bin.below) ? bin.below - 1 : 100
}));

/** Dates the way the reader's language writes them. */
export const formatDate = (value, language, options = { day: 'numeric', month: 'short' }) =>
    new Date(value).toLocaleDateString(language === 'tr' ? 'tr-TR' : 'en-GB', options);

/** A percentage the way the reader's language writes it: %40 in Turkish, 40% in English. */
export const formatPercent = (value, language) => (language === 'tr' ? `%${value}` : `${value}%`);
