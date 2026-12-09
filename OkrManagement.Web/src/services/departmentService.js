import axiosInstance from './axiosInstance';

const departmentService = {
    getAll: async () => {
        const response = await axiosInstance.get('/Department');
        return response.data;
    },
    create: async (data) => {
        const response = await axiosInstance.post('/Department', data);
        return response.data;
    },
    update: async (id, data) => {
        const response = await axiosInstance.put(`/Department/${id}`, data);
        return response.data;
    },
    /** Who runs the department; null leaves it without a manager. */
    setManager: async (id, userId) => {
        const response = await axiosInstance.put(`/Department/${id}/manager`, { userId });
        return response.data;
    },
    delete: async (id) => {
        const response = await axiosInstance.delete(`/Department/${id}`);
        return response.data;
    }
};

export default departmentService;
