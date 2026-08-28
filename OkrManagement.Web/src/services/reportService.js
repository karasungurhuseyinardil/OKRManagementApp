/**
 * Report API Service
 *
 * End-of-period figures, and the same figures as a CSV file.
 */

import axiosInstance from './axiosInstance';
import { MOCK_MODE } from '../config/api';

export const reportService = {
  async getPeriodReport(periodId) {
    if (MOCK_MODE) {
      return null;
    }
    const response = await axiosInstance.get(`/Report/period/${periodId}`);
    return response.data ?? null;
  },

  /**
   * Downloads the CSV. Returned as a blob so the browser saves a file rather
   * than rendering it, and so the request still carries the bearer token.
   */
  async downloadPeriodReport(periodId, fallbackName = 'okr-report.csv') {
    const response = await axiosInstance.get(`/Report/period/${periodId}/export`, {
      responseType: 'blob'
    });

    const disposition = response.headers['content-disposition'] ?? '';
    const match = /filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(disposition);
    const fileName = match ? decodeURIComponent(match[1]) : fallbackName;

    const url = window.URL.createObjectURL(new Blob([response.data], { type: 'text/csv' }));
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;
    document.body.appendChild(link);
    link.click();
    link.remove();
    window.URL.revokeObjectURL(url);

    return fileName;
  }
};
