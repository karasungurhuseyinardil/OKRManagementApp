import axiosInstance from './axiosInstance';

const roleService = {
    getAll: async () => {
        const response = await axiosInstance.get('/Role');
        return response.data;
    },

    create: async (roleData) => {
        const response = await axiosInstance.post('/Role', roleData);
        return response.data;
    },

    update: async (id, roleData) => {
        const response = await axiosInstance.put(`/Role/${id}`, roleData);
        return response.data;
    },

    delete: async (id) => {
        const response = await axiosInstance.delete(`/Role/${id}`);
        return response.data;
    }
};

export default roleService;
