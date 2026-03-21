import { request } from "./http";

export type DocumentStatus = 1 | 2 | 3 | 4 | 5;
export type IndexingJobStatus = 1 | 2 | 3 | 4;
export type IndexingStage = 1 | 2 | 3 | 4 | 5 | 6;

export type DocumentListItem = {
  documentId: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  status: DocumentStatus;
  createdAtUtc: string;
  updatedAtUtc: string;
  lastIndexedAtUtc: string | null;
  indexingJobId: string | null;
  indexingJobStatus: IndexingJobStatus | null;
  indexingStage: IndexingStage | null;
  indexingAttemptCount: number | null;
  indexingProcessedChunkCount: number | null;
  indexingTotalChunkCount: number | null;
  indexingCompletedAtUtc: string | null;
};

export type DocumentListResponse = {
  page: number;
  pageSize: number;
  totalCount: number;
  items: DocumentListItem[];
};

export type DocumentDetails = {
  documentId: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  status: DocumentStatus;
  createdAtUtc: string;
  updatedAtUtc: string;
  lastIndexedAtUtc: string | null;
  failureReason: string | null;
  indexedChunkCount: number;
  indexingJobId: string | null;
  indexingJobStatus: IndexingJobStatus | null;
  indexingStage: IndexingStage | null;
  indexingAttemptCount: number | null;
  indexingProcessedChunkCount: number | null;
  indexingTotalChunkCount: number | null;
  averageChunkLengthChars: number | null;
  averageChunkTokenCount: number | null;
  maxChunkLengthChars: number | null;
  indexingCompletedAtUtc: string | null;
  indexingErrorMessage: string | null;
};

export type DocumentUploadResponse = {
  documentId: string;
  fileName: string;
  contentType: string;
  status: DocumentStatus;
  createdAtUtc: string;
  indexingJobId: string;
  indexingJobStatus: IndexingJobStatus;
};

export type ReindexResponse = {
  documentId: string;
  status: DocumentStatus;
  indexingJobId: string;
  indexingJobStatus: IndexingJobStatus;
  queuedAtUtc: string;
};

export type ListDocumentsParams = {
  page: number;
  pageSize: number;
  query?: string;
  status?: DocumentStatus | "all";
};

export async function listDocuments(params: ListDocumentsParams): Promise<DocumentListResponse> {
  const search = new URLSearchParams({
    page: String(params.page),
    pageSize: String(params.pageSize)
  });

  if (params.query?.trim()) {
    search.set("query", params.query.trim());
  }

  if (params.status && params.status !== "all") {
    search.set("status", String(params.status));
  }

  return request<DocumentListResponse>(`/api/v1/documents?${search.toString()}`);
}

export async function getDocument(documentId: string): Promise<DocumentDetails> {
  return request<DocumentDetails>(`/api/v1/documents/${documentId}`);
}

export async function uploadDocument(file: File): Promise<DocumentUploadResponse> {
  const body = new FormData();
  body.append("file", file);

  return request<DocumentUploadResponse>("/api/v1/documents", {
    method: "POST",
    body
  });
}

export async function reindexDocument(documentId: string): Promise<ReindexResponse> {
  return request<ReindexResponse>(`/api/v1/documents/${documentId}/reindex`, {
    method: "POST"
  });
}

export async function deleteDocument(documentId: string): Promise<void> {
  return request<void>(`/api/v1/documents/${documentId}`, {
    method: "DELETE",
    parseAs: "void"
  });
}
