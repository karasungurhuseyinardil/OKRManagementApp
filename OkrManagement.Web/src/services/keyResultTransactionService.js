/**
 * Key Result Transaction API Service
 *
 * Progress history for a key result: who moved it, from what to what, when.
 */

import axiosInstance from './axiosInstance';
import { MOCK_MODE } from '../config/api';

export const keyResultTransactionService = {
  /**
   * History for one key result, newest first.
   */
  async getByKeyResultId(keyResultId) {
    if (MOCK_MODE) {
      return [];
    }
    const response = await axiosInstance.get(`/KeyResultTransaction/${keyResultId}`);
    return Array.isArray(response.data) ? response.data : [];
  },

  /**
   * Record a check-in. The API takes the acting user from the token.
   */
  async create({ keyResultId, content, startingRate, endingRate }) {
    if (MOCK_MODE) {
      return { message: 'Key Result işlemi başarılı bir şekilde kaydedildi.' };
    }
    const response = await axiosInstance.post('/KeyResultTransaction/create', {
      keyResultId,
      content,
      startingRate,
      endingRate
    });
    return response.data;
  }
};
