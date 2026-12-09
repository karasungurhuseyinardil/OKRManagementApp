/**
 * User API Service
 * 
 * Handles all API calls related to Users
 * Supports MOCK_MODE for testing
 */

import axiosInstance from './axiosInstance';
import { 
  MOCK_MODE, 
  DEMO_USERS,
  DEMO_SUBORDINATES 
} from '../config/api';

export const userService = {
  /**
   * One page of users, optionally filtered by a search term.
   *
   * @returns {Promise<{items: Array, page: number, pageSize: number, totalCount: number, totalPages: number}>}
   */
  async getPage({ search = '', page = 1, pageSize = 25 } = {}) {
    if (MOCK_MODE) {
      const items = DEMO_USERS.map(u => ({
        id: u.id,
        firstName: u.firstName,
        lastName: u.lastName,
        emailAddress: u.email,
        departmentName: u.departmentName,
        isActive: true,
        role: u.roles
      }));
      return { items, page: 1, pageSize, totalCount: items.length, totalPages: 1 };
    }

    const response = await axiosInstance.get('/User/all', {
      params: { search: search || undefined, page, pageSize }
    });

    const payload = response.data?.data ?? response.data;
    return {
      items: Array.isArray(payload?.items) ? payload.items : [],
      page: payload?.page ?? 1,
      pageSize: payload?.pageSize ?? pageSize,
      totalCount: payload?.totalCount ?? 0,
      totalPages: payload?.totalPages ?? 0
    };
  },

  /**
   * Puts a user on a generated temporary password they must replace on their
   * next sign-in. The password comes back once, here - the API has no mail
   * channel, so the administrator passes it on themselves.
   *
   * @returns {Promise<string>} the temporary password
   */
  /** Queues a fresh "choose your password" e-mail; answers with the server's message. */
  async invite(id) {
    const response = await axiosInstance.post(`/User/${id}/invite`);
    return response.data?.message ?? '';
  },

  async resetPassword(id) {
    if (MOCK_MODE) {
      return 'mock-temporary-password';
    }
    const response = await axiosInstance.post(`/User/${id}/reset-password`);
    return response.data?.data ?? '';
  },

  /**
   * Headline counts, computed by the API rather than by downloading every user.
   */
  async getStats() {
    if (MOCK_MODE) {
      return {
        totalUsers: DEMO_USERS.length,
        activeUsers: DEMO_USERS.length,
        adminCount: DEMO_USERS.filter(u => u.roles.includes('Admin')).length,
        managerCount: DEMO_USERS.filter(u => u.roles.includes('Manager')).length
      };
    }
    const response = await axiosInstance.get('/User/stats');
    return response.data ?? { totalUsers: 0, activeUsers: 0, adminCount: 0, managerCount: 0 };
  },

  /**
   * Get user details by ID
   */
  async getById(id) {
    if (MOCK_MODE) {
      const user = DEMO_USERS.find(u => u.id === parseInt(id));
      if (!user) throw new Error('User not found');
      return {
        message: 'Kullanıcı bilgileri getirildi.',
        data: {
          id: user.id,
          firstName: user.firstName,
          lastName: user.lastName,
          emailAddress: user.email,
          departmentName: user.departmentName,
          managerId: user.managerId,
          managerName: user.managerId ? 'Manager Name' : null,
          isActive: true,
          role: user.roles
        }
      };
    }
    const response = await axiosInstance.get(`/User/${id}`);
    return response.data;
  },

  /**
   * Get subordinates of a user (for managers)
   */
  async getSubordinates(id) {
    if (MOCK_MODE) {
      return {
        message: 'Astlar başarıyla getirildi.',
        data: DEMO_SUBORDINATES
      };
    }
    const response = await axiosInstance.get(`/User/subordinates/${id}`);
    return response.data;
  },

  /**
   * Create a new user (Admin only)
   */
  async create(data) {
    if (MOCK_MODE) {
      return { message: 'Kullanıcı başarıyla oluşturuldu.' };
    }
    const response = await axiosInstance.post('/User/create', data);
    return response.data;
  },

  /**
   * Update user
   */
  async update(id, data) {
    if (MOCK_MODE) {
      return { message: 'Kullanıcı başarıyla güncellendi.' };
    }
    const response = await axiosInstance.put(`/User/${id}`, data);
    return response.data;
  },

  /**
   * Delete user (soft delete)
   */
  async delete(id) {
    if (MOCK_MODE) {
      return { message: 'Kullanıcı başarıyla silindi.' };
    }
    const response = await axiosInstance.delete(`/User/${id}`);
    return response.data;
  },

  /**
   * The Excel list to fill in for a bulk import, as a Blob to save.
   */
  async downloadImportTemplate() {
    const response = await axiosInstance.get('/User/import/template', { responseType: 'blob' });
    return response.data;
  },

  /**
   * Uploads a filled-in list. Every row is created, or none: a file with
   * problems comes back with 422 and the rows to fix, which this returns
   * rather than throws.
   *
   * @returns {Promise<{ok: boolean, message: string, data: {dryRun:boolean,rowCount:number,createdCount:number,invitedCount:number,errors:Array<{row:number,column:string,message:string}>}}>}
   */
  async importUsers(file, { dryRun = false } = {}) {
    const form = new FormData();
    form.append('file', file);

    try {
      const response = await axiosInstance.post('/User/import', form, {
        params: { dryRun },
        // Let the browser write the multipart boundary.
        headers: { 'Content-Type': undefined },
        timeout: 120000
      });
      return { ok: true, message: response.data?.message ?? '', data: response.data?.data };
    } catch (error) {
      if (error.response?.status === 422 && error.response.data?.data) {
        return { ok: false, message: error.response.data.message ?? '', data: error.response.data.data };
      }
      throw error;
    }
  },

  /**
   * Assign a role to a user
   */
  async assignRole(userId, roleId) {
    if (MOCK_MODE) {
      return { message: 'Rol başarıyla atandı.' };
    }
    const response = await axiosInstance.post(`/User/${userId}/roles/${roleId}`);
    return response.data;
  },

  /**
   * Remove a role from a user
   */
  async removeRole(userId, roleId) {
    if (MOCK_MODE) {
      return { message: 'Rol başarıyla kaldırıldı.' };
    }
    const response = await axiosInstance.delete(`/User/${userId}/roles/${roleId}`);
    return response.data;
  }
};
