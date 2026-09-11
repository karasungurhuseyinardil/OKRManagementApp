/**
 * OKR Objective API Service
 * 
 * Handles all API calls related to OKR Objectives
 * Supports MOCK_MODE for testing
 */

import axiosInstance from './axiosInstance';
import { 
  MOCK_MODE, 
  DEMO_USER_OKRS 
} from '../config/api';

// Local mock data storage
let mockUserOkrs = [...DEMO_USER_OKRS];
let nextId = 200;

export const okrObjectiveService = {
  /**
   * Get OKR objectives by user ID
   */
  async getByUserId(userId, periodId) {
    if (MOCK_MODE) {
      // Return mock OKRs for any user
      return [...mockUserOkrs];
    }
    const response = await axiosInstance.get(`/OkrObjective/${userId}`, {
      params: periodId ? { periodId } : undefined
    });
    return response.data;
  },

  /**
   * Copies your unfinished objectives from one period into another, key results
   * included, with progress starting over.
   *
   * A department objective reattaches to the company objective of the same
   * title in the target period; linkedToCompanyObjectiveCount says how many
   * found one.
   *
   * @returns {Promise<{copiedObjectiveCount: number, copiedKeyResultCount: number, skippedObjectiveCount: number, linkedToCompanyObjectiveCount: number}>}
   */
  async carryOver({ fromPeriodId, toPeriodId }) {
    if (MOCK_MODE) {
      return { copiedObjectiveCount: 0, copiedKeyResultCount: 0, skippedObjectiveCount: 0, linkedToCompanyObjectiveCount: 0 };
    }
    const response = await axiosInstance.post('/OkrObjective/carry-over', { fromPeriodId, toPeriodId });
    return response.data?.data ?? { copiedObjectiveCount: 0, copiedKeyResultCount: 0, skippedObjectiveCount: 0, linkedToCompanyObjectiveCount: 0 };
  },

  /**
   * Create a new individual OKR objective
   */
  async create(data) {
    if (MOCK_MODE) {
      const newOkr = {
        id: nextId++,
        title: data.title,
        weight: data.weight,
        progress: 0,
        statusId: 1,
        createdDate: new Date().toISOString(),
        updatedDate: new Date().toISOString(),
        createdByUserName: 'Current User',
        totalWeight: 100,
        keyResults: []
      };
      mockUserOkrs.push(newOkr);
      return { message: 'OKR başarılı bir şekilde kaydedildi.' };
    }
    const response = await axiosInstance.post('/OkrObjective/create', data);
    return response.data;
  },

  /**
   * Create a department OKR objective
   */
  async createDepartmentObjective(data) {
    if (MOCK_MODE) {
      return await this.create(data);
    }
    const response = await axiosInstance.post('/OkrObjective/departmentObjectiveCreate', data);
    return response.data;
  },

  /**
   * Update an OKR objective
   */
  async update(id, data) {
    if (MOCK_MODE) {
      const index = mockUserOkrs.findIndex(o => o.id === id);
      if (index === -1) throw new Error('OKR not found');
      mockUserOkrs[index] = { 
        ...mockUserOkrs[index], 
        ...data, 
        updatedDate: new Date().toISOString() 
      };
      return { message: 'OKR başarılı bir şekilde güncellendi.' };
    }
    const response = await axiosInstance.put(`/OkrObjective/${id}`, data);
    return response.data;
  },

  /**
   * Update progress for an OKR objective
   */
  async updateProgress(id, progress) {
    if (MOCK_MODE) {
      const index = mockUserOkrs.findIndex(o => o.id === id);
      if (index === -1) throw new Error('OKR not found');
      mockUserOkrs[index] = { 
        ...mockUserOkrs[index], 
        progress,
        updatedDate: new Date().toISOString() 
      };
      return { message: 'İlerleme başarılı bir şekilde güncellendi.' };
    }
    const response = await axiosInstance.put(`/OkrObjective/${id}`, { progress });
    return response.data;
  },

  /**
   * Update weight for an OKR objective
   */
  async updateWeight(id, weight) {
    if (MOCK_MODE) {
      const index = mockUserOkrs.findIndex(o => o.id === id);
      if (index === -1) throw new Error('OKR not found');
      mockUserOkrs[index] = { 
        ...mockUserOkrs[index], 
        weight,
        updatedDate: new Date().toISOString() 
      };
      return { message: 'Ağırlık başarılı bir şekilde güncellendi.' };
    }
    const response = await axiosInstance.put(`/OkrObjective/${id}`, { weight });
    return response.data;
  },

  /**
   * Update a department OKR objective
   */
  async updateDepartmentObjective(id, data) {
    if (MOCK_MODE) {
      return await this.update(id, data);
    }
    const response = await axiosInstance.put(`/OkrObjective/departmentObjectivePut/${id}`, data);
    return response.data;
  },

  /**
   * Changes an objective's status - completed, cancelled, back in progress -
   * and records why in its history. A cancelled objective stops counting
   * towards anything above it.
   */
  async changeStatus(id, { statusId, content }) {
    if (MOCK_MODE) {
      return await this.update(id, { statusId });
    }
    const response = await axiosInstance.post('/OkrObjectiveTransaction', {
      okrObjectiveId: id,
      statusId,
      content
    });
    return response.data;
  },

  /**
   * Delete an OKR objective
   */
  async delete(id) {
    if (MOCK_MODE) {
      const index = mockUserOkrs.findIndex(o => o.id === id);
      if (index === -1) throw new Error('OKR not found');
      mockUserOkrs.splice(index, 1);
      return { message: 'OKR başarılı bir şekilde silindi.' };
    }
    const response = await axiosInstance.delete(`/OkrObjective/${id}`);
    return response.data;
  }
};
