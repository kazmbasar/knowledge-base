import axios from 'axios';
import type { Document, DocumentList, ChatRequest, ChatResponse, ChatHistory } from '../types';

const API_URL = import.meta.env.VITE_API_URL || 'http://localhost:5000';

const api = axios.create({
    baseURL: API_URL,
    headers: {
        'Content-Type': 'application/json',
    },
});

// Document API
export const documentApi = {
    async upload(file: File): Promise<Document> {
        const formData = new FormData();
        formData.append('file', file);

        const response = await api.post<Document>('/api/documents/upload', formData, {
            headers: { 'Content-Type': 'multipart/form-data' },
        });
        return response.data;
    },

    async getAll(): Promise<DocumentList> {
        const response = await api.get<DocumentList>('/api/documents');
        return response.data;
    },

    async delete(id: string): Promise<void> {
        await api.delete(`/api/documents/${id}`);
    },
};

// Chat API
export const chatApi = {
    async sendMessage(request: ChatRequest): Promise<ChatResponse> {
        const response = await api.post<ChatResponse>('/api/chat', request);
        return response.data;
    },

    async getHistory(sessionId: string): Promise<ChatHistory> {
        const response = await api.get<ChatHistory>(`/api/chat/history/${sessionId}`);
        return response.data;
    },

    async clearHistory(sessionId: string): Promise<void> {
        await api.delete(`/api/chat/history/${sessionId}`);
    },
};

export default api;
