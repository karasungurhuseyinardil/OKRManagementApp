/**
 * Key Result API Service
 * 
 * Handles all API calls related to Key Results
 * Supports MOCK_MODE for testing
 */

import axiosInstance from './axiosInstance';
import { MOCK_MODE } from '../config/api';

let nextKrId = 200;

export const keyResultService = {
  /**
   * Create a new key result
   */
  async create(data) {
    if (MOCK_MODE) {
      const newId = nextKrId++;
      return { 
        data: newId, 
        message: 'Key Result başarılı bir şekilde kaydedildi.' 
      };
    }
    const response = await axiosInstance.post('/KeyResult/create', data);
    return response.data;
  },

  /**
   * Update a key result
   */
  async update(id, data) {
    if (MOCK_MODE) {
      return { message: 'Key Result başarılı bir şekilde güncellendi.' };
    }
    const response = await axiosInstance.put(`/KeyResult/${id}`, data);
    return response.data;
  },

  /**
   * Move the progress: { progress } as a percentage, or { value } for a measured
   * key result, whose progress follows from it. The API writes the history entry in the same step, from
   * the figure it holds, and words it itself when there is no note.
   */
  async checkIn(id, update, note) {
    if (MOCK_MODE) {
      return { message: 'Key Result ilerlemesi başarılı bir şekilde güncellendi.' };
    }
    const response = await axiosInstance.post(`/KeyResult/${id}/check-in`, { ...update, note });
    return response.data;
  },

  /**
   * Delete a key result
   */
  async delete(id) {
    if (MOCK_MODE) {
      return { message: 'Key Result başarılı bir şekilde silindi.' };
    }
    const response = await axiosInstance.delete(`/KeyResult/${id}`);
    return response.data;
  }
};
