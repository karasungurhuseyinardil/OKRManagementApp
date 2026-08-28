/**
 * Notification API Service
 *
 * Every endpoint works on the signed-in user's own notifications; none of them
 * takes a user id.
 */

import axiosInstance from './axiosInstance';
import { MOCK_MODE } from '../config/api';

export const notificationService = {
  async getMine({ unreadOnly = false, take = 20 } = {}) {
    if (MOCK_MODE) {
      return [];
    }
    const response = await axiosInstance.get('/Notification', { params: { unreadOnly, take } });
    return Array.isArray(response.data) ? response.data : [];
  },

  async getUnreadCount() {
    if (MOCK_MODE) {
      return 0;
    }
    const response = await axiosInstance.get('/Notification/unread-count');
    return typeof response.data === 'number' ? response.data : 0;
  },

  async markAsRead(id) {
    const response = await axiosInstance.post(`/Notification/${id}/read`);
    return response.data;
  },

  async markAllAsRead() {
    const response = await axiosInstance.post('/Notification/read-all');
    return response.data;
  }
};
