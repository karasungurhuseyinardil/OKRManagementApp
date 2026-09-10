/**
 * Company Objective API Service
 * 
 * Handles all API calls related to Company Objectives
 * Supports MOCK_MODE for testing
 */

import axiosInstance from './axiosInstance';
import { 
  MOCK_MODE, 
  DEMO_COMPANY_OBJECTIVES 
} from '../config/api';

// Local mock data storage
let mockCompanyObjectives = [...DEMO_COMPANY_OBJECTIVES];
let nextId = 100;

export const companyObjectiveService = {
  /**
   * Get all company objectives
   */
  async getAll(periodId) {
    if (MOCK_MODE) {
      return [...mockCompanyObjectives];
    }
    const response = await axiosInstance.get('/CompanyObjective', {
      params: periodId ? { periodId } : undefined
    });
    return response.data;
  },

  /**
   * Get company objective by ID with OKR objectives
   */
  async getById(id) {
    if (MOCK_MODE) {
      const objective = mockCompanyObjectives.find(o => o.id === id);
      if (!objective) throw new Error('Objective not found');
      return { ...objective };
    }
    const response = await axiosInstance.get(`/CompanyObjective/${id}`);
    return response.data;
  },

  /**
   * Create a new company objective
   */
  async create(data) {
    if (MOCK_MODE) {
      const newObjective = {
        id: nextId++,
        title: data.title,
        weight: data.weight,
        progress: 0,
        statusId: 1,
        createdDate: new Date().toISOString(),
        totalWeight: 100,
        okrObjectives: []
      };
      mockCompanyObjectives.push(newObjective);
      return { message: 'Şirket hedefi başarıyla eklendi.' };
    }
    const response = await axiosInstance.post('/CompanyObjective/add', data);
    return response.data;
  },

  /**
   * Update an existing company objective
   */
  async update(id, data) {
    if (MOCK_MODE) {
      const index = mockCompanyObjectives.findIndex(o => o.id === id);
      if (index === -1) throw new Error('Objective not found');
      mockCompanyObjectives[index] = { ...mockCompanyObjectives[index], ...data };
      return { message: 'Şirket hedefi başarıyla güncellendi.' };
    }
    const response = await axiosInstance.put(`/CompanyObjective/${id}`, data);
    return response.data;
  },

  /**
   * Update progress for a company objective
   */
  async updateProgress(id, progress) {
    if (MOCK_MODE) {
      const index = mockCompanyObjectives.findIndex(o => o.id === id);
      if (index === -1) throw new Error('Objective not found');
      mockCompanyObjectives[index] = { ...mockCompanyObjectives[index], progress };
      return { message: 'Şirket hedefi ilerlemesi başarıyla güncellendi.' };
    }
    const response = await axiosInstance.put(`/CompanyObjective/${id}`, { progress });
    return response.data;
  },

  /**
   * Copies the unfinished company objectives of one period into another.
   * Department objectives carried over afterwards reattach to the copies by
   * title, so this has to run before the department managers carry theirs.
   *
   * @returns {Promise<{copiedCount: number, skippedCount: number}>}
   */
  async carryOver({ fromPeriodId, toPeriodId }) {
    if (MOCK_MODE) {
      return { copiedCount: 0, skippedCount: 0 };
    }
    const response = await axiosInstance.post('/CompanyObjective/carry-over', { fromPeriodId, toPeriodId });
    return response.data?.data ?? { copiedCount: 0, skippedCount: 0 };
  },

  /**
   * Delete a company objective
   */
  async delete(id) {
    if (MOCK_MODE) {
      const index = mockCompanyObjectives.findIndex(o => o.id === id);
      if (index === -1) throw new Error('Objective not found');
      mockCompanyObjectives.splice(index, 1);
      return { message: 'Şirket hedefi başarıyla silindi.' };
    }
    const response = await axiosInstance.delete(`/CompanyObjective/${id}`);
    return response.data;
  }
};
