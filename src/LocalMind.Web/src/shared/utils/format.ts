import type { DocumentStatus, IndexingJobStatus, IndexingStage } from "../api/documents";
import type { TranslationKey } from "../i18n/translations";

export function formatDateTime(value: string, locale: string): string {
  return new Intl.DateTimeFormat(locale, {
    dateStyle: "medium",
    timeStyle: "short"
  }).format(new Date(value));
}

export function formatFileSize(bytes: number, locale: string): string {
  if (bytes < 1024) {
    return `${bytes} B`;
  }

  const units = ["KB", "MB", "GB", "TB"];
  let value = bytes / 1024;
  let unitIndex = 0;

  while (value >= 1024 && unitIndex < units.length - 1) {
    value /= 1024;
    unitIndex += 1;
  }

  return `${new Intl.NumberFormat(locale, {
    minimumFractionDigits: value >= 10 ? 0 : 1,
    maximumFractionDigits: value >= 10 ? 0 : 1
  }).format(value)} ${units[unitIndex]}`;
}

export function getDocumentStatusKey(status: DocumentStatus): TranslationKey {
  switch (status) {
    case 1:
      return "status.document.uploaded";
    case 2:
      return "status.document.processing";
    case 3:
      return "status.document.available";
    case 4:
      return "status.document.failed";
    case 5:
      return "status.document.deleted";
    default:
      return "status.document.unknown";
  }
}

export function getDocumentStatusTone(status: DocumentStatus): "neutral" | "success" | "warning" | "danger" | "info" {
  switch (status) {
    case 1:
      return "info";
    case 2:
      return "warning";
    case 3:
      return "success";
    case 4:
      return "danger";
    case 5:
      return "neutral";
    default:
      return "neutral";
  }
}

export function getIndexingStatusKey(status: IndexingJobStatus): TranslationKey {
  switch (status) {
    case 1:
      return "status.indexing.pending";
    case 2:
      return "status.indexing.processing";
    case 3:
      return "status.indexing.completed";
    case 4:
      return "status.indexing.failed";
    default:
      return "status.indexing.unknown";
  }
}

export function getIndexingStatusTone(status: IndexingJobStatus): "neutral" | "success" | "warning" | "danger" | "info" {
  switch (status) {
    case 1:
      return "info";
    case 2:
      return "warning";
    case 3:
      return "success";
    case 4:
      return "danger";
    default:
      return "neutral";
  }
}

export function getIndexingStageKey(stage: IndexingStage): TranslationKey {
  switch (stage) {
    case 1:
      return "status.stage.pending";
    case 2:
      return "status.stage.extracting";
    case 3:
      return "status.stage.chunking";
    case 4:
      return "status.stage.embedding";
    case 5:
      return "status.stage.completed";
    case 6:
      return "status.stage.failed";
    default:
      return "status.indexing.unknown";
  }
}
