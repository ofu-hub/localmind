import { request } from "./http";

export type SearchResult = {
  documentId: string;
  chunkId: string;
  fileName: string;
  chunkIndex: number;
  content: string;
  textPreview: string;
  score: number;
  pageNumber: number | null;
  sectionTitle: string | null;
  tokenCount: number;
  charStart: number;
  charEnd: number;
};

export type SearchResponse = {
  query: string;
  limit: number;
  results: SearchResult[];
};

export type SearchRequest = {
  query: string;
  limit: number;
  documentIds?: string[];
};

export async function searchDocuments(requestBody: SearchRequest): Promise<SearchResponse> {
  return request<SearchResponse>("/api/v1/search", {
    method: "POST",
    headers: {
      "Content-Type": "application/json"
    },
    body: JSON.stringify(requestBody)
  });
}
