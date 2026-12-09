/**
 * The company an administrator is looking at.
 *
 * Everyone else always sees their own company, and the API ignores the header
 * for them. An administrator sees every company unless they pick one; the pick
 * travels as X-Company-Id on every request.
 */

const STORAGE_KEY = 'okr.companyId';

export const COMPANY_HEADER = 'X-Company-Id';

/** The picked company's id, or null for "all companies". */
export const readSelectedCompanyId = () => {
    const value = Number(localStorage.getItem(STORAGE_KEY));
    return Number.isInteger(value) && value > 0 ? value : null;
};

export const storeSelectedCompanyId = (companyId) => {
    if (companyId) {
        localStorage.setItem(STORAGE_KEY, String(companyId));
    } else {
        localStorage.removeItem(STORAGE_KEY);
    }
};
