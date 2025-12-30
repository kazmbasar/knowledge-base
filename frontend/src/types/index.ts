export interface Document {
    id: string;
    fileName: string;
    originalFileName: string;
    type: string;
    fileSize: number;
    isProcessed: boolean;
    chunkCount: number;
    createdAt: string;
}

export interface DocumentList {
    documents: Document[];
    totalCount: number;
}

export interface ChatRequest {
    message: string;
    sessionId?: string;
}

export interface SourceReference {
    documentId: string;
    fileName: string;
    excerpt: string;
    relevanceScore: number;
}

export interface ChatResponse {
    response: string;
    sessionId: string;
    sources: SourceReference[];
}

export interface ChatMessage {
    id: string;
    isUserMessage: boolean;
    content: string;
    createdAt: string;
    sources?: SourceReference[];
}

export interface ChatHistory {
    sessionId: string;
    messages: ChatMessage[];
}
