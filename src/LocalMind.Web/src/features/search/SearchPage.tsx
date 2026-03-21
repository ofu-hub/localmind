import { useMemo, useState, type FormEvent } from "react";
import { useMutation, useQuery } from "@tanstack/react-query";
import { Link } from "react-router-dom";
import clsx from "clsx";
import { ApiError } from "../../shared/api/http";
import { useI18n } from "../../shared/i18n/I18nProvider";
import { listDocuments } from "../../shared/api/documents";
import { searchDocuments, type SearchResult } from "../../shared/api/search";
import { formatDateTime } from "../../shared/utils/format";
import styles from "./SearchPage.module.css";

const documentSelectionPageSize = 100;
const defaultLimit = 5;

export function SearchPage() {
  const { locale, t } = useI18n();
  const [query, setQuery] = useState("");
  const [selectorQuery, setSelectorQuery] = useState("");
  const [selectedDocumentIds, setSelectedDocumentIds] = useState<string[]>([]);
  const [flashMessage, setFlashMessage] = useState<string | null>(null);

  const documentsQuery = useQuery({
    queryKey: ["documents", "search-selector"],
    queryFn: () =>
      listDocuments({
        page: 1,
        pageSize: documentSelectionPageSize,
        status: 3
      })
  });

  const searchMutation = useMutation({
    mutationFn: (input: string) =>
      searchDocuments({
        query: input,
        limit: defaultLimit,
        documentIds: selectedDocumentIds.length > 0 ? selectedDocumentIds : undefined
      }),
    onSuccess: (response) => {
      setFlashMessage(t("search.flash.results", { count: response.results.length }));
    }
  });

  const availableDocuments = useMemo(() => documentsQuery.data?.items ?? [], [documentsQuery.data]);
  const filteredDocuments = useMemo(() => {
    const normalized = selectorQuery.trim().toLowerCase();
    if (!normalized) {
      return availableDocuments;
    }

    return availableDocuments.filter((document) => document.fileName.toLowerCase().includes(normalized));
  }, [availableDocuments, selectorQuery]);

  const handleToggleDocument = (documentId: string) => {
    setSelectedDocumentIds((current) =>
      current.includes(documentId) ? current.filter((value) => value !== documentId) : [...current, documentId]
    );
  };

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();

    const trimmed = query.trim();
    if (!trimmed) {
      return;
    }

    setFlashMessage(null);
    searchMutation.reset();
    await searchMutation.mutateAsync(trimmed).catch(() => undefined);
  };

  const scopeMeta =
    selectedDocumentIds.length === 0
      ? t("common.globalScope")
      : t("common.selectedCount", { count: selectedDocumentIds.length });

  return (
    <section className={styles.page}>
      <header className={styles.hero}>
        <div className={styles.heroContent}>
          <span className={styles.eyebrow}>{t("search.eyebrow")}</span>
          <h2 className={styles.title}>{t("search.title")}</h2>
          <p className={styles.description}>{t("search.description")}</p>
        </div>
      </header>

      {flashMessage ? <div className={styles.flashMessage}>{flashMessage}</div> : null}
      <MutationErrorBanner error={searchMutation.error} />

      <div className={styles.grid}>
        <aside className={styles.selectorPanel}>
          <div className={styles.panelHeader}>
            <div>
              <p className={styles.panelLabel}>{t("search.scope.label")}</p>
              <h3 className={styles.panelTitle}>{t("search.scope.title")}</h3>
            </div>
            <span className={styles.scopeMeta}>{scopeMeta}</span>
          </div>

          <label className={styles.selectorSearch}>
            <span className={styles.selectorSearchLabel}>{t("common.searchDocuments")}</span>
            <input
              value={selectorQuery}
              onChange={(event) => setSelectorQuery(event.target.value)}
              placeholder={t("common.searchPlaceholderDocuments")}
            />
          </label>

          {documentsQuery.isLoading ? (
            <LoadingState compact />
          ) : documentsQuery.isError ? (
            <ErrorState title={t("search.scope.errorTitle")} detail={getErrorMessage(documentsQuery.error, t)} compact />
          ) : availableDocuments.length === 0 ? (
            <EmptyState title={t("search.scope.emptyTitle")} detail={t("search.scope.emptyDetail")} compact />
          ) : filteredDocuments.length === 0 ? (
            <EmptyState title={t("common.scopeFilterEmptyTitle")} detail={t("common.scopeFilterEmptyDetail")} compact />
          ) : (
            <div className={styles.documentList}>
              {filteredDocuments.map((document) => {
                const checked = selectedDocumentIds.includes(document.documentId);
                return (
                  <label key={document.documentId} className={clsx(styles.documentOption, checked && styles.documentOptionChecked)}>
                    <input type="checkbox" checked={checked} onChange={() => handleToggleDocument(document.documentId)} />
                    <div>
                      <span className={styles.documentName}>{document.fileName}</span>
                      <span className={styles.documentMeta}>
                        {document.contentType} - {formatDateTime(document.updatedAtUtc, locale)}
                      </span>
                    </div>
                  </label>
                );
              })}
            </div>
          )}
        </aside>

        <div className={styles.workspace}>
          <form className={styles.searchForm} onSubmit={(event) => void handleSubmit(event)}>
            <textarea
              value={query}
              onChange={(event) => setQuery(event.target.value)}
              placeholder={t("search.form.placeholder")}
              rows={3}
              disabled={searchMutation.isPending}
            />
            <div className={styles.formFooter}>
              <div className={styles.formMeta}>
                <span>{t("search.form.limit", { count: defaultLimit })}</span>
                <span>{selectedDocumentIds.length === 0 ? t("search.form.scopeAll") : t("search.form.scopeFiltered")}</span>
              </div>
              <button type="submit" className={styles.primaryAction} disabled={searchMutation.isPending || !query.trim()}>
                {searchMutation.isPending ? t("search.form.submitting") : t("search.form.submit")}
              </button>
            </div>
          </form>

          {!searchMutation.data && !searchMutation.isPending ? (
            <EmptyState title={t("search.empty.initialTitle")} detail={t("search.empty.initialDetail")} />
          ) : searchMutation.isPending ? (
            <LoadingState />
          ) : searchMutation.data && searchMutation.data.results.length === 0 ? (
            <EmptyState title={t("search.empty.noMatchesTitle")} detail={t("search.empty.noMatchesDetail")} />
          ) : (
            <div className={styles.resultsList}>
              {searchMutation.data?.results.map((result) => (
                <SearchResultCard key={result.chunkId} result={result} />
              ))}
            </div>
          )}
        </div>
      </div>
    </section>
  );
}

type SearchResultCardProps = {
  result: SearchResult;
};

function SearchResultCard({ result }: SearchResultCardProps) {
  const { t } = useI18n();

  return (
    <article className={styles.resultCard}>
      <div className={styles.resultHeader}>
        <div>
          <Link to={`/documents/${result.documentId}`} className={styles.resultTitle}>
            {result.fileName}
          </Link>
          <p className={styles.resultMeta}>
            {t("chat.citation.chunk", { chunkIndex: result.chunkIndex })}
            {result.pageNumber ? ` - ${t("chat.citation.page", { pageNumber: result.pageNumber })}` : ""}
            {result.sectionTitle ? ` - ${result.sectionTitle}` : ""}
          </p>
        </div>
        <span className={styles.scoreBadge}>{t("search.result.score", { score: result.score.toFixed(3) })}</span>
      </div>

      <p className={styles.resultSnippet}>{result.textPreview || result.content}</p>
      <div className={styles.resultFooter}>
        <span>{t("search.result.tokens", { count: result.tokenCount })}</span>
        <span>{t("search.result.range", { start: result.charStart, end: result.charEnd })}</span>
      </div>
    </article>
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

type LoadingStateProps = {
  compact?: boolean;
};

function LoadingState({ compact = false }: LoadingStateProps) {
  return (
    <div className={clsx(styles.stateCard, compact && styles.stateCardCompact)}>
      <div className={styles.loadingBar} />
      <div className={styles.loadingBarShort} />
      <div className={styles.loadingBar} />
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

function getErrorMessage(error: Error, t: ReturnType<typeof useI18n>["t"]): string {
  if (error instanceof ApiError) {
    return error.message;
  }

  return t("errors.unexpected");
}

