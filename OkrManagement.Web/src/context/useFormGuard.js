import { useCallback } from 'react';
import { useFeedback } from './useFeedback';
import { findInvalidField } from '../components/Feedback/formValidity';

/**
 * Checks a form on submit so a broken constraint becomes an in-app message -
 * on screen and in the notification box, in the chosen language - instead of
 * the browser's own bubble. The form must set noValidate.
 *
 *   const guard = useFormGuard();
 *   <form noValidate onSubmit={(e) => guard(e, handleSave)}>
 *
 * The handler is handed over inside the event, not while rendering: a handler
 * wrapped during render reads, to React, as one that might run during render.
 */
export const useFormGuard = () => {
    const { notifyError } = useFeedback();

    return useCallback((event, handler) => {
        const problem = findInvalidField(event.currentTarget);

        if (problem) {
            event.preventDefault();
            notifyError(problem.key, problem.params);
            return;
        }

        return handler(event);
    }, [notifyError]);
};
