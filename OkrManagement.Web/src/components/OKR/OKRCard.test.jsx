import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import OKRCard from './OKRCard';
import { FeedbackContext } from '../../context/feedbackContext';
import { I18nContext } from '../../context/i18nContext';

const i18n = { language: 'en', setLanguage: () => {}, t: (key) => key };
const feedback = { notifyError: vi.fn() };

const renderCard = (props) => render(
    <I18nContext.Provider value={i18n}>
        <FeedbackContext.Provider value={feedback}>
            <OKRCard
                objective={{ id: 5, title: 'Ship it', weight: 10, progress: 20, statusId: 1, keyResults: [] }}
                {...props}
            />
        </FeedbackContext.Provider>
    </I18nContext.Provider>
);

describe('OKRCard', () => {
    const openWeightEditor = async () => {
        await userEvent.click(screen.getByTitle('okrCard.clickToEditWeight'));
        const input = screen.getByRole('spinbutton');
        await userEvent.clear(input);
        await userEvent.type(input, '35');
        await userEvent.click(screen.getByTitle('common.save'));
        return input;
    };

    it('keeps the editor and what was typed when saving failed', async () => {
        const onWeightUpdate = vi.fn().mockResolvedValue(false);
        renderCard({ onWeightUpdate });

        await openWeightEditor();

        await waitFor(() => expect(screen.getByTitle('common.save').disabled).toBe(false));
        expect(onWeightUpdate).toHaveBeenCalledWith(5, 35);
        expect(screen.getByRole('spinbutton').valueAsNumber).toBe(35);
    });

    it('closes the editor once saved', async () => {
        renderCard({ onWeightUpdate: vi.fn().mockResolvedValue(undefined) });

        await openWeightEditor();

        await waitFor(() => expect(screen.queryByRole('spinbutton')).toBeNull());
    });

    it.each([
        [1, 'okrCard.statusInProgress', 'badge-primary'],
        [2, 'okrCard.statusCompleted', 'badge-success'],
        [3, 'okrCard.statusCancelled', 'badge-danger'],
    ])('colours status %i by what it means', (statusId, label, badge) => {
        renderCard({ objective: { id: 1, title: 'x', weight: 1, statusId, keyResults: [] } });

        expect(screen.getByText(label).classList.contains(badge)).toBe(true);
    });

    describe('with a measured key result', () => {
        const keyResult = {
            id: 9, title: 'Faster replies', weight: 1, progress: 50,
            startValue: 48, targetValue: 24, currentValue: 36, unit: 'hours'
        };

        const open = async (props, kr = keyResult) => {
            renderCard({
                objective: { id: 5, title: 'Ship it', weight: 10, statusId: 1, keyResults: [kr] },
                ...props
            });
            await userEvent.click(document.querySelector('.expand-btn'));
        };

        it('shows the value and asks for one instead of a percentage', async () => {
            const onKeyResultProgressUpdate = vi.fn().mockResolvedValue(undefined);
            await open({ onKeyResultProgressUpdate });

            expect(screen.getByText('36 hours')).toBeTruthy();

            await userEvent.click(screen.getByTitle('okrCard.clickToEditValue'));
            const input = screen.getByLabelText('okrCard.currentValue');
            await userEvent.clear(input);
            expect(screen.getByTitle('common.save').disabled).toBe(true);

            await userEvent.type(input, '30.5{Enter}');
            expect(onKeyResultProgressUpdate).toHaveBeenCalledWith(9, { value: 30.5 });
        });

        it('leaves the value out while its progress comes from other people', async () => {
            await open({ onKeyResultProgressUpdate: vi.fn() }, { ...keyResult, isProgressDerived: true });

            expect(screen.queryByText('36 hours')).toBeNull();
            expect(screen.queryByTitle('okrCard.clickToEditValue')).toBeNull();
        });
    });

    it('still sends a percentage for a key result without a target', async () => {
        const onKeyResultProgressUpdate = vi.fn().mockResolvedValue(undefined);
        renderCard({
            objective: {
                id: 5, title: 'Ship it', weight: 10, statusId: 1,
                keyResults: [{ id: 3, title: 'Plain', weight: 1, progress: 40, targetValue: null }]
            },
            onKeyResultProgressUpdate
        });

        await userEvent.click(document.querySelector('.expand-btn'));
        await userEvent.click(screen.getByTitle('okrCard.clickToEditProgress'));
        await userEvent.click(screen.getByTitle('common.save'));

        expect(onKeyResultProgressUpdate).toHaveBeenCalledWith(3, { progress: 40 });
    });
});
