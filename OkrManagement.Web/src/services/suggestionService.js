/**
 * Suggestion API Service
 *
 * A suggestion is a key result a manager sends to a team member. The receiver
 * accepts it - which turns it into one of their objectives - or rejects it.
 */

import axiosInstance from './axiosInstance';
import { MOCK_MODE } from '../config/api';

export const suggestionService = {
  /**
   * Suggestions waiting on one user. The API allows only the receiver
   * (or an admin/manager) to read them.
   */
  async getPending(receiverId) {
    if (MOCK_MODE) {
      return [];
    }
    const response = await axiosInstance.get(`/Suggestion/${receiverId}`);
    return Array.isArray(response.data) ? response.data : [];
  },

  /**
   * Send a key result to one or more users. The sender comes from the token.
   */
  async assign({ keyResultId, receiverIds }) {
    if (MOCK_MODE) {
      return { message: 'İşlem başarıyla gerçekleşti.' };
    }
    const response = await axiosInstance.post('/Suggestion/add', { keyResultId, receiverIds });
    return response.data;
  },

  /**
   * Accept a suggestion. The API creates the objective for the receiver.
   */
  async approve(suggestionId) {
    if (MOCK_MODE) {
      return { message: 'İşlem başarıyla gerçekleşti.' };
    }
    const response = await axiosInstance.post(`/Suggestion/approve/${suggestionId}`);
    return response.data;
  },

  /**
   * Reject a suggestion.
   */
  async decline(suggestionId) {
    if (MOCK_MODE) {
      return { message: 'İşlem başarıyla gerçekleşti.' };
    }
    const response = await axiosInstance.delete(`/Suggestion/${suggestionId}`);
    return response.data;
  }
};
