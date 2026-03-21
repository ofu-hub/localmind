import { useMemo, useState, type FormEvent } from "react";
import { useMutation, useQuery } from "@tanstack/react-query";
import { Link } from "react-router-dom";
import clsx from "clsx";
import { ApiError } from "../../shared/api/http";
import { listDocuments } from "../../shared/api/documents";
import { searchDocuments, type SearchResult } from "../../shared/api/search";
import { formatDateTime } from "../../shared/utils/format";
import styles from "./SearchPage.module.css";

const documentSelectionPageSize = 100;
const defaultLimit = 5;

export function SearchPage() {
  const [query, setQuery] = useState("");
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
      setFlashMessage(`Retrieved ${response.results.length} result(s) for inspection.`);
    }
  });

  const availableDocuments = useMemo(() => documentsQuery.data?.items ?? [], [documentsQuery.data]);

  const handleToggleDocument = (documentId: string) => {
    setSelectedDocumentIds((current) =>
      current.includes(documentId)
        ? current.filter((value) => value !== documentId)
        : [...current, documentId]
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

  return (
    <section className={styles.page}>
      <header className={styles.hero}>
        <div>
          <span className={styles.eyebrow}>Search</span>
          <h2 className={styles.title}>Inspect retrieval quality before you trust generation.</h2>
          <p className={styles.description}>
            This screen exists to show what semantic search is actually returning. Use it to debug scope, relevance,
            and source quality independently from chat.
          </p>
        </div>
      </header>

      {flashMessage ? <div className={styles.flashMessage}>{flashMessage}</div> : null}
      <MutationErrorBanner error={searchMutation.error} />

      <div className={styles.grid}>
        <aside className={styles.selectorPanel}>
          <div className={styles.panelHeader}>
            <div>
              <p className={styles.panelLabel}>Retrieval Scope</p>
              <h3 className={styles.panelTitle}>Limit search to specific documents</h3>
            </div>
            <span className={styles.scopeMeta}>
              {selectedDocumentIds.length === 0 ? "Global scope" : `${selectedDocumentIds.length} selected`}
            </span>
          </div>

          {documentsQuery.isLoading ? (
            <LoadingState compact />
          ) : documentsQuery.isError ? (
            <ErrorState title="Could not load document scope" detail={getErrorMessage(documentsQuery.error)} compact />
          ) : availableDocuments.length === 0 ? (
            <EmptyState title="No indexed documents yet" detail="Upload and index at least one document before searching." compact />
          ) : (
            <div className={styles.documentList}>
              {availableDocuments.map((document) => {
                const checked = selectedDocumentIds.includes(document.documentId);
                return (
                  <label key={document.documentId} className={clsx(styles.documentOption, checked && styles.documentOptionChecked)}>
                    <input
                      type="checkbox"
                      checked={checked}
                      onChange={() => handleToggleDocument(document.documentId)}
                    />
                    <div>
                      <span className={styles.documentName}>{document.fileName}</span>
                      <span className={styles.documentMeta}>
                        {document.contentType} - {formatDateTime(document.updatedAtUtc)}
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
              placeholder="Search for a concept, phrase, or topic across the current scope..."
              rows={3}
              disabled={searchMutation.isPending}
            />
            <div className={styles.formFooter}>
              <div className={styles.formMeta}>
                <span>Limit: {defaultLimit}</span>
                <span>{selectedDocumentIds.length === 0 ? "Searching all indexed documents" : "Searching selected documents only"}</span>
              </div>
              <button type="submit" className={styles.primaryAction} disabled={searchMutation.isPending || !query.trim()}>
                {searchMutation.isPending ? "Searching..." : "Run Search"}
              </button>
            </div>
          </form>

          {!searchMutation.data && !searchMutation.isPending ? (
            <EmptyState
              title="No search has been run yet"
              detail="Submit a query to inspect the semantic retrieval layer and its source metadata."
            />
          ) : searchMutation.isPending ? (
            <LoadingState />
          ) : searchMutation.data && searchMutation.data.results.length === 0 ? (
            <EmptyState
              title="No matches found"
              detail="Try broadening the query or removing document filters to widen the retrieval scope."
            />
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
  return (
    <article className={styles.resultCard}>
      <div className={styles.resultHeader}>
        <div>
          <Link to={`/documents/${result.documentId}`} className={styles.resultTitle}>
            {result.fileName}
          </Link>
          <p className={styles.resultMeta}>
            Chunk {result.chunkIndex}
            {result.pageNumber ? ` - Page ${result.pageNumber}` : ""}
            {result.sectionTitle ? ` - ${result.sectionTitle}` : ""}
          </p>
        </div>
        <span className={styles.scoreBadge}>Score {result.score.toFixed(3)}</span>
      </div>

      <p className={styles.resultSnippet}>{result.textPreview || result.content}</p>
      <div className={styles.resultFooter}>
        <span>Tokens {result.tokenCount}</span>
        <span>
          Range {result.charStart}-{result.charEnd}
        </span>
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
