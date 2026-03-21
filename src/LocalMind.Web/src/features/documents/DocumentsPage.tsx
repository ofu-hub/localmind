import { useDeferredValue, useEffect, useMemo, useState, type ChangeEvent } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useNavigate, useParams } from "react-router-dom";
import clsx from "clsx";
import {
  deleteDocument,
  DocumentStatus,
  getDocument,
  listDocuments,
  reindexDocument,
  uploadDocument,
  type DocumentDetails,
  type DocumentListItem
} from "../../shared/api/documents";
import { ApiError } from "../../shared/api/http";
import {
  formatDateTime,
  formatFileSize,
  getDocumentStatusLabel,
  getDocumentStatusTone,
  getIndexingStatusLabel,
  getIndexingStatusTone
} from "../../shared/utils/format";
import styles from "./DocumentsPage.module.css";

const pageSize = 10;

const statusOptions: Array<{ value: "all" | DocumentStatus; label: string }> = [
  { value: "all", label: "All statuses" },
  { value: 1, label: "Uploaded" },
  { value: 2, label: "Processing" },
  { value: 3, label: "Available" },
  { value: 4, label: "Failed" },
  { value: 5, label: "Deleted" }
];

export function DocumentsPage() {
  const navigate = useNavigate();
  const { documentId } = useParams();
  const queryClient = useQueryClient();

  const [query, setQuery] = useState("");
  const [status, setStatus] = useState<"all" | DocumentStatus>("all");
  const [page, setPage] = useState(1);
  const [flashMessage, setFlashMessage] = useState<string | null>(null);
  const deferredQuery = useDeferredValue(query);

  const documentsQuery = useQuery({
    queryKey: ["documents", page, pageSize, deferredQuery, status],
    queryFn: () =>
      listDocuments({
        page,
        pageSize,
        query: deferredQuery,
        status
      }),
    refetchInterval: 5000
  });

  const selectedDocumentQuery = useQuery({
    queryKey: ["documents", "details", documentId],
    queryFn: () => getDocument(documentId!),
    enabled: Boolean(documentId),
    refetchInterval: 5000
  });

  const documents = documentsQuery.data;

  const totalPages = useMemo(() => {
    if (!documents) {
      return 1;
    }

    return Math.max(1, Math.ceil(documents.totalCount / documents.pageSize));
  }, [documents]);

  useEffect(() => {
    if (page > totalPages) {
      setPage(totalPages);
    }
  }, [page, totalPages]);

  const uploadMutation = useMutation({
    mutationFn: uploadDocument,
    onSuccess: (response) => {
      setFlashMessage(`Uploaded ${response.fileName}. Background indexing is now queued.`);
      void queryClient.invalidateQueries({ queryKey: ["documents"] });
      navigate(`/documents/${response.documentId}`);
    }
  });

  const reindexMutation = useMutation({
    mutationFn: reindexDocument,
    onSuccess: (response) => {
      setFlashMessage(`Reindex queued for document ${response.documentId}.`);
      void queryClient.invalidateQueries({ queryKey: ["documents"] });
      void queryClient.invalidateQueries({ queryKey: ["documents", "details", response.documentId] });
    }
  });

  const deleteMutation = useMutation({
    mutationFn: deleteDocument,
    onSuccess: (_, deletedDocumentId) => {
      setFlashMessage("Document deleted and cleanup completed.");
      void queryClient.invalidateQueries({ queryKey: ["documents"] });
      void queryClient.removeQueries({ queryKey: ["documents", "details", deletedDocumentId] });
      if (documentId === deletedDocumentId) {
        navigate("/documents");
      }
    }
  });

  const handleUploadChange = async (event: ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0];
    if (!file) {
      return;
    }

    setFlashMessage(null);
    uploadMutation.reset();
    await uploadMutation.mutateAsync(file).catch(() => undefined);
    event.target.value = "";
  };

  const handleReindex = async (targetDocumentId: string) => {
    setFlashMessage(null);
    reindexMutation.reset();
    await reindexMutation.mutateAsync(targetDocumentId).catch(() => undefined);
  };

  const handleDelete = async (targetDocument: DocumentListItem | DocumentDetails) => {
    const confirmed = window.confirm(`Delete ${targetDocument.fileName}? This removes local file storage, metadata, and vectors.`);
    if (!confirmed) {
      return;
    }

    setFlashMessage(null);
    deleteMutation.reset();
    await deleteMutation.mutateAsync(targetDocument.documentId).catch(() => undefined);
  };

  return (
    <section className={styles.page}>
      <header className={styles.hero}>
        <div>
          <span className={styles.eyebrow}>Documents</span>
          <h2 className={styles.title}>Operate the document pipeline without leaving the product surface.</h2>
          <p className={styles.description}>
            Upload source files, watch indexing states settle, and inspect the latest lifecycle details before moving
            into search and chat.
          </p>
        </div>

        <label className={styles.uploadButton}>
          <input
            className={styles.uploadInput}
            type="file"
            accept=".pdf,.txt,.md"
            onChange={(event) => {
              void handleUploadChange(event);
            }}
            disabled={uploadMutation.isPending}
          />
          <span>{uploadMutation.isPending ? "Uploading..." : "Upload Document"}</span>
        </label>
      </header>

      <div className={styles.toolbar}>
        <label className={styles.searchField}>
          <span className={styles.fieldLabel}>Search by file name</span>
          <input
            value={query}
            placeholder="Try: notes, contracts, launch-plan"
            onChange={(event) => {
              setPage(1);
              setQuery(event.target.value);
            }}
          />
        </label>

        <label className={styles.filterField}>
          <span className={styles.fieldLabel}>Status</span>
          <select
            value={status}
            onChange={(event) => {
              setPage(1);
              setStatus(event.target.value === "all" ? "all" : Number(event.target.value) as DocumentStatus);
            }}
          >
            {statusOptions.map((option) => (
              <option key={String(option.value)} value={option.value}>
                {option.label}
              </option>
            ))}
          </select>
        </label>
      </div>

      {flashMessage ? <div className={styles.flashMessage}>{flashMessage}</div> : null}
      <MutationErrorBanner error={uploadMutation.error ?? reindexMutation.error ?? deleteMutation.error} />

      <div className={styles.grid}>
        <div className={styles.listCard}>
          <div className={styles.cardHeader}>
            <div>
              <p className={styles.cardLabel}>Library</p>
              <h3 className={styles.cardTitle}>Tracked documents</h3>
            </div>
            {documents ? (
              <span className={styles.resultMeta}>{documents.totalCount} total</span>
            ) : null}
          </div>

          {documentsQuery.isLoading ? (
            <DocumentsLoadingState />
          ) : documentsQuery.isError ? (
            <ErrorState title="Could not load documents" detail={getErrorMessage(documentsQuery.error)} />
          ) : !documents || documents.items.length === 0 ? (
            <EmptyState
              title="No documents yet"
              detail="Upload a PDF, TXT, or Markdown file to start the indexing pipeline."
            />
          ) : (
            <>
              <div className={styles.tableWrap}>
                <table className={styles.table}>
                  <thead>
                    <tr>
                      <th>Document</th>
                      <th>Status</th>
                      <th>Indexing</th>
                      <th>Updated</th>
                      <th className={styles.actionsColumn}>Actions</th>
                    </tr>
                  </thead>
                  <tbody>
                    {documents.items.map((item) => {
                      const isSelected = item.documentId === documentId;
                      return (
                        <tr key={item.documentId} className={isSelected ? styles.selectedRow : undefined}>
                          <td>
                            <button
                              type="button"
                              className={styles.documentButton}
                              onClick={() => navigate(`/documents/${item.documentId}`)}
                            >
                              <span className={styles.documentName}>{item.fileName}</span>
                              <span className={styles.documentMeta}>
                                {item.contentType} - {formatFileSize(item.sizeBytes)}
                              </span>
                            </button>
                          </td>
                          <td>
                            <StatusBadge tone={getDocumentStatusTone(item.status)}>
                              {getDocumentStatusLabel(item.status)}
                            </StatusBadge>
                          </td>
                          <td>
                            {item.indexingJobStatus ? (
                              <div className={styles.indexingCell}>
                                <StatusBadge tone={getIndexingStatusTone(item.indexingJobStatus)}>
                                  {getIndexingStatusLabel(item.indexingJobStatus)}
                                </StatusBadge>
                                <span className={styles.indexingMeta}>
                                  {item.indexingAttemptCount ? `Attempt ${item.indexingAttemptCount}` : "No attempts yet"}
                                </span>
                              </div>
                            ) : (
                              <span className={styles.mutedText}>No job yet</span>
                            )}
                          </td>
                          <td>
                            <span className={styles.documentMeta}>{formatDateTime(item.updatedAtUtc)}</span>
                          </td>
                          <td>
                            <div className={styles.rowActions}>
                              <button
                                type="button"
                                className={styles.secondaryAction}
                                onClick={() => {
                                  void handleReindex(item.documentId);
                                }}
                                disabled={reindexMutation.isPending || item.status === 5}
                              >
                                Reindex
                              </button>
                              <button
                                type="button"
                                className={styles.dangerAction}
                                onClick={() => {
                                  void handleDelete(item);
                                }}
                                disabled={deleteMutation.isPending}
                              >
                                Delete
                              </button>
                            </div>
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>

              <div className={styles.pagination}>
                <button type="button" onClick={() => setPage((current) => Math.max(1, current - 1))} disabled={page <= 1}>
                  Previous
                </button>
                <span>
                  Page {page} of {totalPages}
                </span>
                <button
                  type="button"
                  onClick={() => setPage((current) => Math.min(totalPages, current + 1))}
                  disabled={page >= totalPages}
                >
                  Next
                </button>
              </div>
            </>
          )}
        </div>

        <DocumentDetailsPanel
          isOpen={Boolean(documentId)}
          document={selectedDocumentQuery.data}
          isLoading={selectedDocumentQuery.isLoading}
          error={selectedDocumentQuery.isError ? selectedDocumentQuery.error : null}
          onClose={() => navigate("/documents")}
          onReindex={() => {
            if (documentId) {
              void handleReindex(documentId);
            }
          }}
          onDelete={() => {
            if (selectedDocumentQuery.data) {
              void handleDelete(selectedDocumentQuery.data);
            }
          }}
          isReindexing={reindexMutation.isPending}
          isDeleting={deleteMutation.isPending}
        />
      </div>
    </section>
  );
}

type DocumentDetailsPanelProps = {
  isOpen: boolean;
  document: DocumentDetails | undefined;
  isLoading: boolean;
  error: Error | null;
  onClose: () => void;
  onReindex: () => void;
  onDelete: () => void;
  isReindexing: boolean;
  isDeleting: boolean;
};

function DocumentDetailsPanel({
  isOpen,
  document,
  isLoading,
  error,
  onClose,
  onReindex,
  onDelete,
  isReindexing,
  isDeleting
}: DocumentDetailsPanelProps) {
  if (!isOpen) {
    return null;
  }

  return (
    <aside className={styles.detailsPanel}>
      <div className={styles.detailsHeader}>
        <div>
          <p className={styles.cardLabel}>Document Details</p>
          <h3 className={styles.cardTitle}>{document?.fileName ?? "Loading..."}</h3>
        </div>
        <button type="button" className={styles.closeButton} onClick={onClose} aria-label="Close details panel">
          x
        </button>
      </div>

      {isLoading ? (
        <DocumentsLoadingState compact />
      ) : error ? (
        <ErrorState title="Could not load document details" detail={getErrorMessage(error)} compact />
      ) : !document ? (
        <EmptyState title="Document not found" detail="The selected document is no longer available." compact />
      ) : (
        <>
          <div className={styles.detailsStack}>
            <div className={styles.heroTile}>
              <StatusBadge tone={getDocumentStatusTone(document.status)}>
                {getDocumentStatusLabel(document.status)}
              </StatusBadge>
              <p className={styles.heroMeta}>
                {document.contentType} - {formatFileSize(document.sizeBytes)}
              </p>
            </div>

            <DetailGrid
              items={[
                { label: "Created", value: formatDateTime(document.createdAtUtc) },
                { label: "Updated", value: formatDateTime(document.updatedAtUtc) },
                { label: "Last indexed", value: formatNullableDate(document.lastIndexedAtUtc) },
                { label: "Indexed chunks", value: String(document.indexedChunkCount) }
              ]}
            />

            <section className={styles.section}>
              <div className={styles.sectionHeader}>
                <h4>Latest indexing job</h4>
                {document.indexingJobStatus ? (
                  <StatusBadge tone={getIndexingStatusTone(document.indexingJobStatus)}>
                    {getIndexingStatusLabel(document.indexingJobStatus)}
                  </StatusBadge>
                ) : null}
              </div>

              <DetailGrid
                items={[
                  { label: "Job ID", value: document.indexingJobId ?? "None" },
                  { label: "Attempts", value: document.indexingAttemptCount?.toString() ?? "0" },
                  { label: "Completed", value: formatNullableDate(document.indexingCompletedAtUtc) },
                  { label: "Failure", value: document.indexingErrorMessage ?? document.failureReason ?? "None" }
                ]}
              />
            </section>
          </div>

          <div className={styles.panelActions}>
            <button type="button" className={styles.primaryAction} onClick={onReindex} disabled={isReindexing || isDeleting}>
              {isReindexing ? "Reindexing..." : "Reindex"}
            </button>
            <button type="button" className={styles.dangerAction} onClick={onDelete} disabled={isDeleting}>
              {isDeleting ? "Deleting..." : "Delete"}
            </button>
          </div>
        </>
      )}
    </aside>
  );
}

type DetailGridProps = {
  items: Array<{ label: string; value: string }>;
};

function DetailGrid({ items }: DetailGridProps) {
  return (
    <dl className={styles.detailGrid}>
      {items.map((item) => (
        <div key={item.label} className={styles.detailCard}>
          <dt>{item.label}</dt>
          <dd>{item.value}</dd>
        </div>
      ))}
    </dl>
  );
}

type StatusBadgeProps = {
  children: string;
  tone: "neutral" | "success" | "warning" | "danger" | "info";
};

function StatusBadge({ children, tone }: StatusBadgeProps) {
  return <span className={clsx(styles.badge, styles[`badge${capitalize(tone)}`])}>{children}</span>;
}

type DocumentsLoadingStateProps = {
  compact?: boolean;
};

function DocumentsLoadingState({ compact = false }: DocumentsLoadingStateProps) {
  return (
    <div className={clsx(styles.stateCard, compact && styles.stateCardCompact)}>
      <div className={styles.loadingBar} />
      <div className={styles.loadingBarShort} />
      <div className={styles.loadingBar} />
    </div>
  );
}

type EmptyStateProps = {
  title: string;
  detail: string;
  compact?: boolean;
};

function EmptyState({ title, detail, compact = false }: EmptyStateProps) {
  return (
    <div className={clsx(styles.stateCard, compact && styles.stateCardCompact)}>
      <h4>{title}</h4>
      <p>{detail}</p>
    </div>
  );
}

type ErrorStateProps = {
  title: string;
  detail: string;
  compact?: boolean;
};

function ErrorState({ title, detail, compact = false }: ErrorStateProps) {
  return (
    <div className={clsx(styles.stateCard, styles.stateError, compact && styles.stateCardCompact)}>
      <h4>{title}</h4>
      <p>{detail}</p>
    </div>
  );
}

type MutationErrorBannerProps = {
  error: Error | null;
};

function MutationErrorBanner({ error }: MutationErrorBannerProps) {
  if (!error) {
    return null;
  }

  return <div className={styles.errorBanner}>{getErrorMessage(error)}</div>;
}

function getErrorMessage(error: Error): string {
  if (error instanceof ApiError) {
    return error.message;
  }

  return "An unexpected error occurred while talking to the LocalMind API.";
}

function capitalize(value: string): string {
  return value.charAt(0).toUpperCase() + value.slice(1);
}

function formatNullableDate(value: string | null): string {
  return value ? formatDateTime(value) : "Not available";
}






