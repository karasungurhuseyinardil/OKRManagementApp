/**
 * Company API Service
 *
 * Companies are kept apart: each user sees only their own. Only an
 * administrator lists every company, adds one or switches one off.
 */

import axiosInstance from './axiosInstance';

export const companyService = {
    /** @returns {Promise<Array<{id:number,name:string,isActive:boolean,userCount:number,departmentCount:number}>>} */
    async getAll() {
        const response = await axiosInstance.get('/Company');
        return Array.isArray(response.data) ? response.data : (response.data?.data ?? []);
    },

    async create(name) {
        const response = await axiosInstance.post('/Company', { name });
        return response.data;
    },

    async update(id, { name, isActive }) {
        const response = await axiosInstance.put(`/Company/${id}`, { name, isActive });
        return response.data;
    }
};
