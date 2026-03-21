import { request } from "./http";

export type MessageRole = 1 | 2;

export type ChatCitation = {
  documentId: string;
  fileName: string;
  chunkId: string;
  chunkIndex: number;
  snippet: string;
  pageNumber: number | null;
  sectionTitle: string | null;
};

export type ChatMessage = {
  messageId: string;
  role: MessageRole;
  content: string;
  citations: ChatCitation[];
  provider: string | null;
  model: string | null;
  createdAtUtc: string;
};

export type ChatSession = {
  chatSessionId: string;
  createdAtUtc: string;
  updatedAtUtc: string;
  messages: ChatMessage[];
};

export type CreateChatSessionResponse = {
  chatSessionId: string;
  createdAtUtc: string;
};

export type PostChatMessageRequest = {
  content: string;
  topK: number;
  documentIds?: string[];
};

export async function createChatSession(): Promise<CreateChatSessionResponse> {
  return request<CreateChatSessionResponse>("/api/v1/chat/sessions", {
    method: "POST"
  });
}

export async function getChatSession(sessionId: string): Promise<ChatSession> {
  return request<ChatSession>(`/api/v1/chat/sessions/${sessionId}`);
}

export async function postChatMessage(
  sessionId: string,
  requestBody: PostChatMessageRequest
): Promise<ChatMessage> {
  return request<ChatMessage>(`/api/v1/chat/sessions/${sessionId}/messages`, {
    method: "POST",
    headers: {
      "Content-Type": "application/json"
    },
    body: JSON.stringify(requestBody)
  });
}
