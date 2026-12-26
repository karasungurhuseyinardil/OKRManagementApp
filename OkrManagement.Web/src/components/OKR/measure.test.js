import { describe, expect, it } from 'vitest';
import { formatMeasure, measureChanges, toMeasureForm, toMeasurePayload } from './measure';

const measured = { startValue: 0, targetValue: 50, currentValue: 10, unit: 'days' };

describe('formatMeasure', () => {
    it.each([
        [1250.5, 'müşteri', 'tr', '1.250,5 müşteri'],
        [1250.5, 'customers', 'en', '1,250.5 customers'],
        [68, '%', 'tr', '%68'],
        [68, '%', 'en', '68%'],
        [7, null, 'en', '7'],
    ])('writes %s %s in %s', (value, unit, language, expected) => {
        expect(formatMeasure(value, unit, language)).toBe(expected);
    });
});

describe('measureChanges', () => {
    it('sends nothing when nothing was changed', () => {
        expect(measureChanges(measured, toMeasureForm(measured))).toEqual({});
        expect(measureChanges({ targetValue: null }, toMeasureForm({ targetValue: null }))).toEqual({});
        expect(measureChanges({ ...measured, unit: null }, toMeasureForm({ ...measured, unit: null }))).toEqual({});
    });

    it('sends only what was changed', () => {
        expect(measureChanges(measured, { ...toMeasureForm(measured), targetValue: '40' })).toEqual({ targetValue: 40 });
        expect(measureChanges(measured, { ...toMeasureForm(measured), unit: ' ' })).toEqual({ unit: '' });
    });

    it('says so when a key result stops being measured', () => {
        expect(measureChanges(measured, { ...toMeasureForm(measured), measured: false })).toEqual({ isMeasured: false });
    });
});

it('a percentage key result is created without a measure', () => {
    expect(toMeasurePayload(toMeasureForm())).toEqual({});
});
