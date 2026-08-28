/**
 * Audit Log API Service
 *
 * Read-only: entries are written by the API when actions happen, never by a
 * client.
 */

import axiosInstance from './axiosInstance';
import { MOCK_MODE } from '../config/api';

export const auditLogService = {
  /**
   * One page of the log, newest first.
   *
   * @returns {Promise<{items: Array, page: number, pageSize: number, totalCount: number, totalPages: number}>}
   */
  async getPage({ action = '', search = '', page = 1, pageSize = 25 } = {}) {
    if (MOCK_MODE) {
      return { items: [], page: 1, pageSize, totalCount: 0, totalPages: 0 };
    }

    const response = await axiosInstance.get('/AuditLog', {
      params: {
        action: action || undefined,
        search: search || undefined,
        page,
        pageSize
      }
    });

    const payload = response.data?.data ?? response.data;
    return {
      items: Array.isArray(payload?.items) ? payload.items : [],
      page: payload?.page ?? 1,
      pageSize: payload?.pageSize ?? pageSize,
      totalCount: payload?.totalCount ?? 0,
      totalPages: payload?.totalPages ?? 0
    };
  }
};
