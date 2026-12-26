import { render, screen } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import ErrorBoundary from './ErrorBoundary';
import { I18nContext } from '../../context/i18nContext';

const Broken = () => {
    throw new Error('broken page');
};

const renderInside = (children) => render(
    <I18nContext.Provider value={{ t: (key) => key }}>
        <ErrorBoundary>{children}</ErrorBoundary>
    </I18nContext.Provider>
);

describe('ErrorBoundary', () => {
    beforeEach(() => vi.spyOn(console, 'error').mockImplementation(() => {}));
    afterEach(() => vi.restoreAllMocks());

    it('offers a way out instead of a blank window', () => {
        renderInside(<Broken />);

        expect(screen.getByRole('alert')).toBeTruthy();
        expect(screen.getByRole('button', { name: 'errorBoundary.reload' })).toBeTruthy();
    });

    it('stays out of the way otherwise', () => {
        renderInside(<p>fine</p>);

        expect(screen.getByText('fine')).toBeTruthy();
        expect(screen.queryByRole('alert')).toBeNull();
    });
});
