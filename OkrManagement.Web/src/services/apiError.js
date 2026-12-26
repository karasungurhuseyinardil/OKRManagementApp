/**
 * The API's own words for a refusal: its message, or the first thing its
 * validation found wrong. Undefined when it said nothing.
 */
export const apiErrorMessage = (error) => {
    const data = error.response?.data;
    return data?.message || Object.values(data?.errors ?? {}).flat()[0];
};
