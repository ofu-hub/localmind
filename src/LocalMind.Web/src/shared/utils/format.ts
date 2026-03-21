import type { DocumentStatus, IndexingJobStatus } from "../api/documents";

export function formatDateTime(value: string): string {
  return new Intl.DateTimeFormat("en", {
    dateStyle: "medium",
    timeStyle: "short"
  }).format(new Date(value));
}

export function formatFileSize(bytes: number): string {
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

  return `${value.toFixed(value >= 10 ? 0 : 1)} ${units[unitIndex]}`;
}

export function getDocumentStatusLabel(status: DocumentStatus): string {
  switch (status) {
    case 1:
      return "Uploaded";
    case 2:
      return "Processing";
    case 3:
      return "Available";
    case 4:
      return "Failed";
    case 5:
      return "Deleted";
    default:
      return "Unknown";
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

export function getIndexingStatusLabel(status: IndexingJobStatus): string {
  switch (status) {
    case 1:
      return "Pending";
    case 2:
      return "Processing";
    case 3:
      return "Completed";
    case 4:
      return "Failed";
    default:
      return "Unknown";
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
