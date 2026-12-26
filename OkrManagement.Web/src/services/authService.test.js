import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { authService } from './authService';

/**
 * Two tabs share one stored pair of tokens. A second tab is played by changing
 * the stored tokens while this one waits its turn.
 */
describe('refreshSession', () => {
    let exchange;

    beforeEach(() => {
        localStorage.clear();
        exchange = vi.spyOn(authService, 'exchangeRefreshToken').mockResolvedValue('renewed');
    });

    afterEach(() => {
        vi.restoreAllMocks();
        delete navigator.locks;
    });

    const withLock = (beforeTurn = () => {}) => {
        const request = vi.fn(async (name, callback) => {
            beforeTurn();
            return callback();
        });
        Object.defineProperty(navigator, 'locks', { value: { request }, configurable: true });
        return request;
    };

    it('renews when the refused token is still the stored one', async () => {
        const request = withLock();
        authService.setToken('old');

        await expect(authService.refreshSession('old')).resolves.toBe('renewed');
        expect(request).toHaveBeenCalledOnce();
    });

    it('takes the token another tab got while this one waited, and spends nothing', async () => {
        withLock(() => authService.setToken('from-the-other-tab'));
        authService.setToken('old');

        await expect(authService.refreshSession('old')).resolves.toBe('from-the-other-tab');
        expect(exchange).not.toHaveBeenCalled();
    });

    it('does not renew a session another tab signed out of', async () => {
        exchange.mockRestore();
        withLock(() => authService.logout());
        authService.setToken('old');
        authService.setRefreshToken('refresh');

        await expect(authService.refreshSession('old')).resolves.toBeNull();
    });

    it('still renews where the browser has no locks', async () => {
        authService.setToken('old');

        await expect(authService.refreshSession('old')).resolves.toBe('renewed');
    });
});
