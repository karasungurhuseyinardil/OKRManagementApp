import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import Login from './Login';
import { AuthContext } from '../../context/authContext';
import { I18nContext } from '../../context/i18nContext';
import { authService } from '../../services';

const i18n = { language: 'en', languages: [], setLanguage: () => {}, t: (key) => key };

const renderLogin = (auth) => render(
    <I18nContext.Provider value={i18n}>
        <AuthContext.Provider value={auth}>
            <MemoryRouter><Login /></MemoryRouter>
        </AuthContext.Provider>
    </I18nContext.Provider>
);

describe('Login', () => {
    beforeEach(() => vi.restoreAllMocks());

    it('offers the demo accounts only where the server has them', async () => {
        const check = vi.spyOn(authService, 'isDemoAvailable').mockResolvedValue(false);
        renderLogin({ login: vi.fn(), demoLogin: vi.fn() });

        await waitFor(() => expect(check).toHaveBeenCalled());
        expect(screen.queryByText('login.demoManager')).toBeNull();
    });

    it('signs in to the demo account that was picked, and says why it could not', async () => {
        vi.spyOn(authService, 'isDemoAvailable').mockResolvedValue(true);
        const demoLogin = vi.fn().mockResolvedValue({ success: false, message: 'Not today' });
        renderLogin({ login: vi.fn(), demoLogin });

        await userEvent.click(await screen.findByText('login.demoMember'));

        expect(demoLogin).toHaveBeenCalledWith('member');
        expect(await screen.findByText('Not today')).toBeTruthy();
    });
});
