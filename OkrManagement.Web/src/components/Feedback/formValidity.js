/**
 * Form validity, reported by the app instead of the browser.
 *
 * Forms keep their constraints where they are - required, type="email",
 * min/max, minLength/maxLength - and the browser still decides what is valid.
 * What it no longer does is say so: its bubble is not an in-app message, never
 * reaches the notification box, and speaks the browser's language rather than
 * the one picked in the app. Forms set noValidate, and this reads the verdict
 * and words it.
 *
 * The message names no field. A field label would be captured in the language
 * of the moment and then sit, untranslated, inside a sentence the box re-words
 * later; the field is focused and highlighted instead, which says which one.
 */

/** The first constraint a field breaks, as a message key and its values. */
const describe = (field) => {
    const { validity } = field;

    if (validity.valueMissing) return { key: 'validation.required' };
    if (validity.typeMismatch) {
        return { key: field.type === 'email' ? 'validation.email' : 'validation.invalid' };
    }
    if (validity.badInput) {
        return { key: field.type === 'number' ? 'validation.number' : 'validation.invalid' };
    }
    if (validity.rangeUnderflow) return { key: 'validation.min', params: { min: field.min } };
    if (validity.rangeOverflow) return { key: 'validation.max', params: { max: field.max } };
    if (validity.tooShort) return { key: 'validation.tooShort', params: { min: field.minLength } };
    if (validity.tooLong) return { key: 'validation.tooLong', params: { max: field.maxLength } };
    if (validity.stepMismatch) return { key: 'validation.step' };

    return { key: 'validation.invalid' };
};

const clearWhenEdited = (field) => {
    const clear = () => {
        field.removeAttribute('aria-invalid');
        field.removeEventListener('input', clear);
        field.removeEventListener('change', clear);
    };

    field.addEventListener('input', clear);
    field.addEventListener('change', clear);
};

/**
 * Checks a form. When something is wrong, highlights and focuses the first
 * offending field and returns what to say about it; otherwise returns null.
 */
export const findInvalidField = (form) => {
    if (!form || form.checkValidity()) {
        return null;
    }

    const field = [...form.elements].find((element) => element.willValidate && !element.validity.valid);
    if (!field) {
        return { key: 'validation.invalid' };
    }

    field.setAttribute('aria-invalid', 'true');
    clearWhenEdited(field);
    field.focus();

    return describe(field);
};
