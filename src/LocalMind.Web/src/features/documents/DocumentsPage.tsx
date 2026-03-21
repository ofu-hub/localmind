import { useDeferredValue, useEffect, useMemo, useState, type ChangeEvent } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useNavigate, useParams } from "react-router-dom";
import clsx from "clsx";
import {
  deleteDocument,
  getDocument,
  listDocuments,
  reindexDocument,
  uploadDocument,
  type DocumentDetails,
  type DocumentListItem,
  type DocumentStatus
} from "../../shared/api/documents";
import { ApiError } from "../../shared/api/http";
import { useI18n } from "../../shared/i18n/I18nProvider";
import {
  formatDateTime,
  formatFileSize,
  getDocumentStatusKey,
  getDocumentStatusTone,
  getIndexingStatusKey,
  getIndexingStatusTone
} from "../../shared/utils/format";
import styles from "./DocumentsPage.module.css";

const pageSize = 10;

export function DocumentsPage() {
  const navigate = useNavigate();
  const { documentId } = useParams();
  const queryClient = useQueryClient();
  const { locale, t } = useI18n();

  const [query, setQuery] = useState("");
  const [status, setStatus] = useState<"all" | DocumentStatus>("all");
  const [page, setPage] = useState(1);
  const [flashMessage, setFlashMessage] = useState<string | null>(null);
  const deferredQuery = useDeferredValue(query);

  const statusOptions: Array<{ value: "all" | DocumentStatus; label: string }> = [
    { value: "all", label: t("documents.status.all") },
    { value: 1, label: t("documents.status.uploaded") },
    { value: 2, label: t("documents.status.processing") },
    { value: 3, label: t("documents.status.available") },
    { value: 4, label: t("documents.status.failed") },
    { value: 5, label: t("documents.status.deleted") }
  ];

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
  const hasDetailsPanel = Boolean(documentId);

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
      setFlashMessage(t("documents.flash.uploaded", { fileName: response.fileName }));
      void queryClient.invalidateQueries({ queryKey: ["documents"] });
      navigate(`/documents/${response.documentId}`);
    }
  });

  const reindexMutation = useMutation({
    mutationFn: reindexDocument,
    onSuccess: (response) => {
      setFlashMessage(t("documents.flash.reindexQueued", { documentId: response.documentId }));
      void queryClient.invalidateQueries({ queryKey: ["documents"] });
      void queryClient.invalidateQueries({ queryKey: ["documents", "details", response.documentId] });
    }
  });

  const deleteMutation = useMutation({
    mutationFn: deleteDocument,
    onSuccess: (_, deletedDocumentId) => {
      setFlashMessage(t("documents.flash.deleted"));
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
    const confirmed = window.confirm(
      t("documents.deleteConfirm", {
        fileName: targetDocument.fileName
      })
    );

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
        <div className={styles.heroContent}>
          <span className={styles.eyebrow}>{t("documents.eyebrow")}</span>
          <h2 className={styles.title}>{t("documents.title")}</h2>
          <p className={styles.description}>{t("documents.description")}</p>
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
          <span>{uploadMutation.isPending ? t("documents.uploading") : t("documents.upload")}</span>
        </label>
      </header>

      <div className={styles.toolbar}>
        <label className={styles.searchField}>
          <span className={styles.fieldLabel}>{t("documents.searchLabel")}</span>
          <input
            value={query}
            placeholder={t("documents.searchPlaceholder")}
            onChange={(event) => {
              setPage(1);
              setQuery(event.target.value);
            }}
          />
        </label>

        <label className={styles.filterField}>
          <span className={styles.fieldLabel}>{t("documents.statusLabel")}</span>
          <select
            value={status}
            onChange={(event) => {
              setPage(1);
              setStatus(event.target.value === "all" ? "all" : (Number(event.target.value) as DocumentStatus));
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

      <div className={clsx(styles.grid, hasDetailsPanel ? styles.gridWithPanel : styles.gridSingleColumn)}>
        <div className={styles.listCard}>
          <div className={styles.cardHeader}>
            <div>
              <p className={styles.cardLabel}>{t("documents.libraryLabel")}</p>
              <h3 className={styles.cardTitle}>{t("documents.libraryTitle")}</h3>
            </div>
            {documents ? (
              <span className={styles.resultMeta}>{t("documents.libraryTotal", { count: documents.totalCount })}</span>
            ) : null}
          </div>

          {documentsQuery.isLoading ? (
            <DocumentsLoadingState />
          ) : documentsQuery.isError ? (
            <ErrorState title={t("documents.error.listTitle")} detail={getErrorMessage(documentsQuery.error, t)} />
          ) : !documents || documents.items.length === 0 ? (
            <EmptyState title={t("documents.empty.title")} detail={t("documents.empty.detail")} />
          ) : (
            <>
              <div className={styles.tableWrap}>
                <table className={styles.table}>
                  <thead>
                    <tr>
                      <th>{t("documents.table.document")}</th>
                      <th>{t("documents.table.status")}</th>
                      <th>{t("documents.table.indexing")}</th>
                      <th>{t("documents.table.updated")}</th>
                      <th className={styles.actionsColumn}>{t("documents.table.actions")}</th>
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
                                {item.contentType} - {formatFileSize(item.sizeBytes, locale)}
                              </span>
                            </button>
                          </td>
                          <td>
                            <StatusBadge tone={getDocumentStatusTone(item.status)}>
                              {t(getDocumentStatusKey(item.status))}
                            </StatusBadge>
                          </td>
                          <td>
                            {item.indexingJobStatus ? (
                              <div className={styles.indexingCell}>
                                <StatusBadge tone={getIndexingStatusTone(item.indexingJobStatus)}>
                                  {t(getIndexingStatusKey(item.indexingJobStatus))}
                                </StatusBadge>
                                <span className={styles.indexingMeta}>
                                  {item.indexingAttemptCount
                                    ? t("documents.table.attempt", { count: item.indexingAttemptCount })
                                    : t("documents.table.noAttemptsYet")}
                                </span>
                              </div>
                            ) : (
                              <span className={styles.mutedText}>{t("documents.table.noJobYet")}</span>
                            )}
                          </td>
                          <td>
                            <span className={styles.documentMeta}>{formatDateTime(item.updatedAtUtc, locale)}</span>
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
                                {t("documents.action.reindex")}
                              </button>
                              <button
                                type="button"
                                className={styles.dangerAction}
                                onClick={() => {
                                  void handleDelete(item);
                                }}
                                disabled={deleteMutation.isPending}
                              >
                                {t("documents.action.delete")}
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
                  {t("common.previous")}
                </button>
                <span>{t("common.pageOf", { page, totalPages })}</span>
                <button
                  type="button"
                  onClick={() => setPage((current) => Math.min(totalPages, current + 1))}
                  disabled={page >= totalPages}
                >
                  {t("common.next")}
                </button>
              </div>
            </>
          )}
        </div>

        <DocumentDetailsPanel
          isOpen={hasDetailsPanel}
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
  const { locale, t } = useI18n();

  if (!isOpen) {
    return null;
  }

  return (
    <aside className={styles.detailsPanel}>
      <div className={styles.detailsHeader}>
        <div>
          <p className={styles.cardLabel}>{t("documents.details.label")}</p>
          <h3 className={styles.cardTitle}>{document?.fileName ?? t("common.loading")}</h3>
        </div>
        <button type="button" className={styles.closeButton} onClick={onClose} aria-label={t("documents.details.close")}>
          Г—
        </button>
      </div>

      {isLoading ? (
        <DocumentsLoadingState compact />
      ) : error ? (
        <ErrorState title={t("documents.error.detailsTitle")} detail={getErrorMessage(error, t)} compact />
      ) : !document ? (
        <EmptyState title={t("documents.details.notFoundTitle")} detail={t("documents.details.notFoundDetail")} compact />
      ) : (
        <>
          <div className={styles.detailsStack}>
            <div className={styles.heroTile}>
              <StatusBadge tone={getDocumentStatusTone(document.status)}>
                {t(getDocumentStatusKey(document.status))}
              </StatusBadge>
              <p className={styles.heroMeta}>
                {document.contentType} - {formatFileSize(document.sizeBytes, locale)}
              </p>
            </div>

            <DetailGrid
              items={[
                { label: t("documents.details.created"), value: formatDateTime(document.createdAtUtc, locale) },
                { label: t("documents.details.updated"), value: formatDateTime(document.updatedAtUtc, locale) },
                { label: t("documents.details.lastIndexed"), value: formatNullableDate(document.lastIndexedAtUtc, locale, t) },
                { label: t("documents.details.indexedChunks"), value: String(document.indexedChunkCount) }
              ]}
            />

            <section className={styles.section}>
              <div className={styles.sectionHeader}>
                <h4>{t("documents.details.latestJob")}</h4>
                {document.indexingJobStatus ? (
                  <StatusBadge tone={getIndexingStatusTone(document.indexingJobStatus)}>
                    {t(getIndexingStatusKey(document.indexingJobStatus))}
                  </StatusBadge>
                ) : null}
              </div>

              <DetailGrid
                items={[
                  { label: t("documents.details.jobId"), value: document.indexingJobId ?? t("common.none") },
                  { label: t("documents.details.attempts"), value: document.indexingAttemptCount?.toString() ?? "0" },
                  { label: t("documents.details.completed"), value: formatNullableDate(document.indexingCompletedAtUtc, locale, t) },
                  {
                    label: t("documents.details.failure"),
                    value: document.indexingErrorMessage ?? document.failureReason ?? t("common.none")
                  }
                ]}
              />
            </section>
          </div>

          <div className={styles.panelActions}>
            <button type="button" className={styles.primaryAction} onClick={onReindex} disabled={isReindexing || isDeleting}>
              {isReindexing ? t("documents.action.reindexing") : t("documents.action.reindex")}
            </button>
            <button type="button" className={styles.dangerAction} onClick={onDelete} disabled={isDeleting}>
              {isDeleting ? t("documents.action.deleting") : t("documents.action.delete")}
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
  const { t } = useI18n();

  if (!error) {
    return null;
  }

  return <div className={styles.errorBanner}>{getErrorMessage(error, t)}</div>;
}

function getErrorMessage(
  error: Error,
  t: (key: "errors.unexpected", values?: Record<string, string | number>) => string
): string {
  if (error instanceof ApiError) {
    return error.message;
  }

  return t("errors.unexpected");
}

function capitalize(value: string): string {
  return value.charAt(0).toUpperCase() + value.slice(1);
}

function formatNullableDate(
  value: string | null,
  locale: string,
  t: (key: "common.notAvailable", values?: Record<string, string | number>) => string
): string {
  return value ? formatDateTime(value, locale) : t("common.notAvailable");
}

