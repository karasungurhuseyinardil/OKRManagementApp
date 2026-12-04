/**
 * Dashboard API Service
 *
 * The figures behind the dashboards. The server computes them once, so the web
 * and the mobile app show the same numbers; this only asks for them.
 *
 * Every call takes { periodId, scope, userId, departmentId }. scope is one of
 * me, team, department, company; the API answers 403 for one the caller may
 * not read.
 */

import axiosInstance from './axiosInstance';

const params = ({ periodId, scope = 'me', userId, departmentId } = {}) => ({
  periodId: periodId ?? undefined,
  scope,
  userId: userId ?? undefined,
  departmentId: departmentId ?? undefined
});

export const dashboardService = {
  async getSummary(query) {
    const response = await axiosInstance.get('/Dashboard/summary', { params: params(query) });
    return response.data;
  },

  async getTrend(query) {
    const response = await axiosInstance.get('/Dashboard/trend', { params: params(query) });
    return response.data;
  },

  /** by: 'department' or 'user'. */
  async getBreakdown(query, by = 'department') {
    const response = await axiosInstance.get('/Dashboard/breakdown', { params: { ...params(query), by } });
    return response.data;
  },

  async getAttention(query) {
    const response = await axiosInstance.get('/Dashboard/attention', { params: params(query) });
    return response.data;
  },

  async getAlignment(periodId) {
    const response = await axiosInstance.get('/Dashboard/alignment', {
      params: { periodId: periodId ?? undefined }
    });
    return response.data;
  }
};
