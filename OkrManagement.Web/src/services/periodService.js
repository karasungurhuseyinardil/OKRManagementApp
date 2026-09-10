/**
 * Period API Service
 *
 * OKR cycles. Every objective belongs to one, and the picker in the header
 * decides which cycle the views open on.
 */

import axiosInstance from './axiosInstance';
import { MOCK_MODE } from '../config/api';

export const periodService = {
  async getAll() {
    if (MOCK_MODE) {
      return [];
    }
    const response = await axiosInstance.get('/Period');
    return Array.isArray(response.data) ? response.data : [];
  },

  /**
   * The cycle new objectives land in. Returns null when none is marked yet.
   */
  async getCurrent() {
    if (MOCK_MODE) {
      return null;
    }
    try {
      const response = await axiosInstance.get('/Period/current');
      return response.data ?? null;
    } catch {
      return null;
    }
  },

  async create({ name, startDate, endDate, isCurrent }) {
    const response = await axiosInstance.post('/Period', { name, startDate, endDate, isCurrent });
    return response.data;
  },

  async update(id, { name, startDate, endDate }) {
    const response = await axiosInstance.put(`/Period/${id}`, { name, startDate, endDate });
    return response.data;
  },

  /**
   * Marks a cycle finished. Its objectives keep reading and reporting; the API
   * refuses every write to them afterwards.
   */
  async close(id) {
    const response = await axiosInstance.post(`/Period/${id}/close`);
    return response.data;
  },

  async reopen(id) {
    const response = await axiosInstance.post(`/Period/${id}/reopen`);
    return response.data;
  },

  async setCurrent(id) {
    const response = await axiosInstance.post(`/Period/${id}/current`);
    return response.data;
  },

  async delete(id) {
    const response = await axiosInstance.delete(`/Period/${id}`);
    return response.data;
  }
};
