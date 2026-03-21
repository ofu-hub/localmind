import { request } from "./http";

export type AiSettings = {
  chatProvider: string;
  chatModel: string;
  embeddingProvider: string;
  embeddingModel: string;
  updatedAtUtc: string | null;
  isPersisted: boolean;
};

export type UpdateAiSettingsRequest = {
  chatProvider: string;
  chatModel: string;
  embeddingProvider: string;
  embeddingModel: string;
};

export async function getAiSettings(): Promise<AiSettings> {
  return request<AiSettings>("/api/v1/settings/ai");
}

export async function updateAiSettings(requestBody: UpdateAiSettingsRequest): Promise<AiSettings> {
  return request<AiSettings>("/api/v1/settings/ai", {
    method: "PUT",
    headers: {
      "Content-Type": "application/json"
    },
    body: JSON.stringify(requestBody)
  });
}
