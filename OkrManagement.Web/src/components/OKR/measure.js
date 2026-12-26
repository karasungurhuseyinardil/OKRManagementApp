/**
 * Measured key results: a start, a target and the value today, in a unit.
 * One without a target is tracked as a plain percentage.
 */

const locale = (language) => (language === 'tr' ? 'tr-TR' : 'en-US');

export const isMeasured = (keyResult) => keyResult.targetValue !== null && keyResult.targetValue !== undefined;

/** "1.250 müşteri", "%68" / "68%". */
export const formatMeasure = (value, unit, language) => {
    const number = Number(value ?? 0).toLocaleString(locale(language), { maximumFractionDigits: 4 });

    if (!unit) return number;
    if (unit === '%') return language === 'tr' ? `%${number}` : `${number}%`;
    return `${number} ${unit}`;
};

/** What the measure inputs hold while they are being edited: text, as typed. */
export const toMeasureForm = (keyResult) => (keyResult && isMeasured(keyResult)
    ? {
        measured: true,
        startValue: String(keyResult.startValue ?? 0),
        targetValue: String(keyResult.targetValue),
        unit: keyResult.unit ?? ''
    }
    : { measured: false, startValue: '0', targetValue: '', unit: '' });

/** The same as the API takes it; nothing at all for a plain percentage. */
export const toMeasurePayload = (form) => (form.measured
    ? {
        startValue: Number(form.startValue || 0),
        targetValue: Number(form.targetValue),
        unit: form.unit.trim()
    }
    : {});

/** Only what differs from the key result, for a partial update. */
export const measureChanges = (keyResult, form) => {
    if (!form.measured) {
        return isMeasured(keyResult) ? { isMeasured: false } : {};
    }

    const next = toMeasurePayload(form);
    if (!isMeasured(keyResult)) return next;

    return Object.fromEntries(
        Object.entries(next).filter(([field, value]) => value !== (keyResult[field] ?? ''))
    );
};
