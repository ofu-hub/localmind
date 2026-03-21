import { useEffect, useMemo, useRef, useState, type FormEvent } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Link, useNavigate, useParams } from "react-router-dom";
import clsx from "clsx";
import { createChatSession, getChatSession, postChatMessage, type ChatCitation, type ChatMessage } from "../../shared/api/chat";
import { listDocuments } from "../../shared/api/documents";
import { ApiError } from "../../shared/api/http";
import { useI18n } from "../../shared/i18n/I18nProvider";
import { formatDateTime } from "../../shared/utils/format";
import styles from "./ChatPage.module.css";

const documentSelectionPageSize = 100;
const defaultTopK = 5;

export function ChatPage() {
  const navigate = useNavigate();
  const { sessionId } = useParams();
  const queryClient = useQueryClient();
  const messagesEndRef = useRef<HTMLDivElement | null>(null);
  const { locale, t } = useI18n();

  const [composerValue, setComposerValue] = useState("");
  const [selectorQuery, setSelectorQuery] = useState("");
  const [selectedDocumentIds, setSelectedDocumentIds] = useState<string[]>([]);
  const [flashMessage, setFlashMessage] = useState<string | null>(null);

  const documentsQuery = useQuery({
    queryKey: ["documents", "chat-selector"],
    queryFn: () =>
      listDocuments({
        page: 1,
        pageSize: documentSelectionPageSize,
        status: 3
      })
  });

  const sessionQuery = useQuery({
    queryKey: ["chat", "session", sessionId],
    queryFn: () => getChatSession(sessionId!),
    enabled: Boolean(sessionId),
    refetchInterval: 5000
  });

  useEffect(() => {
    if (sessionQuery.data) {
      messagesEndRef.current?.scrollIntoView({ behavior: "smooth", block: "end" });
    }
  }, [sessionQuery.data]);

  const createSessionMutation = useMutation({
    mutationFn: createChatSession,
    onSuccess: (response) => {
      setFlashMessage(t("chat.flash.sessionCreated"));
      navigate(`/chat/${response.chatSessionId}`);
    }
  });

  const sendMessageMutation = useMutation({
    mutationFn: async (content: string) =>
      postChatMessage(sessionId!, {
        content,
        topK: defaultTopK,
        documentIds: selectedDocumentIds.length > 0 ? selectedDocumentIds : undefined
      }),
    onSuccess: async () => {
      setComposerValue("");
      setFlashMessage(t("chat.flash.answerGenerated"));
      await queryClient.invalidateQueries({ queryKey: ["chat", "session", sessionId] });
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

  const selectedDocuments = useMemo(
    () => availableDocuments.filter((document) => selectedDocumentIds.includes(document.documentId)),
    [availableDocuments, selectedDocumentIds]
  );

  const handleCreateSession = async () => {
    setFlashMessage(null);
    createSessionMutation.reset();
    await createSessionMutation.mutateAsync().catch(() => undefined);
  };

  const handleToggleDocument = (documentId: string) => {
    setSelectedDocumentIds((current) =>
      current.includes(documentId) ? current.filter((value) => value !== documentId) : [...current, documentId]
    );
  };

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();

    const content = composerValue.trim();
    if (!content || !sessionId) {
      return;
    }

    setFlashMessage(null);
    sendMessageMutation.reset();
    await sendMessageMutation.mutateAsync(content).catch(() => undefined);
  };

  const mutationError = createSessionMutation.error ?? sendMessageMutation.error;
  const scopeMeta =
    selectedDocumentIds.length === 0
      ? t("common.globalScope")
      : t("chat.scope.selected", { count: selectedDocumentIds.length });

  return (
    <section className={styles.page}>
      <header className={styles.hero}>
        <div className={styles.heroContent}>
          <span className={styles.eyebrow}>{t("chat.eyebrow")}</span>
          <h2 className={styles.title}>{t("chat.title")}</h2>
          <p className={styles.description}>{t("chat.description")}</p>
        </div>

        <button
          type="button"
          className={styles.primaryAction}
          onClick={() => {
            void handleCreateSession();
          }}
          disabled={createSessionMutation.isPending}
        >
          {createSessionMutation.isPending ? t("chat.creatingSession") : t("chat.newSession")}
        </button>
      </header>

      {flashMessage ? <div className={styles.flashMessage}>{flashMessage}</div> : null}
      <MutationErrorBanner error={mutationError} />

      <div className={styles.grid}>
        <aside className={styles.selectorPanel}>
          <div className={styles.panelHeader}>
            <div>
              <p className={styles.panelLabel}>{t("chat.scope.label")}</p>
              <h3 className={styles.panelTitle}>{t("chat.scope.title")}</h3>
            </div>
            <span className={styles.scopeMeta}>{scopeMeta}</span>
          </div>

          <p className={styles.scopeDescription}>{t("chat.scope.description")}</p>

          <label className={styles.selectorSearch}>
            <span className={styles.selectorSearchLabel}>{t("common.searchDocuments")}</span>
            <input
              value={selectorQuery}
              onChange={(event) => setSelectorQuery(event.target.value)}
              placeholder={t("common.searchPlaceholderDocuments")}
            />
          </label>

          {selectedDocuments.length > 0 ? (
            <div className={styles.selectedPills}>
              {selectedDocuments.map((document) => (
                <button
                  key={document.documentId}
                  type="button"
                  className={styles.scopePill}
                  onClick={() => handleToggleDocument(document.documentId)}
                >
                  {document.fileName}
                </button>
              ))}
            </div>
          ) : null}

          {documentsQuery.isLoading ? (
            <LoadingState compact />
          ) : documentsQuery.isError ? (
            <ErrorState title={t("chat.scope.errorTitle")} detail={getErrorMessage(documentsQuery.error, t)} compact />
          ) : availableDocuments.length === 0 ? (
            <EmptyState title={t("chat.scope.emptyTitle")} detail={t("chat.scope.emptyDetail")} compact />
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
          {!sessionId ? (
            <EmptyState title={t("chat.workspace.noSessionTitle")} detail={t("chat.workspace.noSessionDetail")} />
          ) : sessionQuery.isLoading ? (
            <LoadingState />
          ) : sessionQuery.isError ? (
            <ErrorState title={t("chat.workspace.errorTitle")} detail={getErrorMessage(sessionQuery.error, t)} />
          ) : !sessionQuery.data ? (
            <EmptyState title={t("chat.workspace.missingTitle")} detail={t("chat.workspace.missingDetail")} />
          ) : (
            <>
              <div className={styles.workspaceHeader}>
                <div>
                  <p className={styles.panelLabel}>{t("chat.workspace.label")}</p>
                  <h3 className={styles.panelTitle}>{t("chat.workspace.title")}</h3>
                </div>
                <div className={styles.sessionMeta}>
                  <span>{t("chat.workspace.created", { value: formatDateTime(sessionQuery.data.createdAtUtc, locale) })}</span>
                  <span>{t("chat.workspace.updated", { value: formatDateTime(sessionQuery.data.updatedAtUtc, locale) })}</span>
                </div>
              </div>

              <div className={styles.messageStream}>
                {sessionQuery.data.messages.length === 0 ? (
                  <EmptyState title={t("chat.workspace.readyTitle")} detail={t("chat.workspace.readyDetail")} compact />
                ) : (
                  sessionQuery.data.messages.map((message) => <MessageCard key={message.messageId} message={message} />)
                )}
                <div ref={messagesEndRef} />
              </div>

              <form className={styles.composer} onSubmit={(event) => void handleSubmit(event)}>
                <textarea
                  value={composerValue}
                  onChange={(event) => setComposerValue(event.target.value)}
                  placeholder={t("chat.composer.placeholder")}
                  rows={4}
                  disabled={sendMessageMutation.isPending}
                />
                <div className={styles.composerFooter}>
                  <div className={styles.composerMeta}>
                    <span>{t("chat.composer.topK", { count: defaultTopK })}</span>
                    <span>
                      {selectedDocumentIds.length === 0 ? t("chat.composer.scopeAll") : t("chat.composer.scopeFiltered")}
                    </span>
                  </div>
                  <button
                    type="submit"
                    className={styles.primaryAction}
                    disabled={sendMessageMutation.isPending || !composerValue.trim() || !sessionId}
                  >
                    {sendMessageMutation.isPending ? t("chat.composer.sending") : t("chat.composer.send")}
                  </button>
                </div>
              </form>
            </>
          )}
        </div>
      </div>
    </section>
  );
}

type MessageCardProps = {
  message: ChatMessage;
};

function MessageCard({ message }: MessageCardProps) {
  const { locale, t } = useI18n();
  const isAssistant = message.role === 2;

  return (
    <article className={clsx(styles.messageCard, isAssistant ? styles.assistantMessage : styles.userMessage)}>
      <div className={styles.messageHeader}>
        <div>
          <span className={styles.messageRole}>{isAssistant ? t("chat.message.assistant") : t("chat.message.user")}</span>
          <span className={styles.messageTimestamp}>{formatDateTime(message.createdAtUtc, locale)}</span>
        </div>
        {isAssistant && message.provider && message.model ? <span className={styles.modelMeta}>{`${message.provider} - ${message.model}`}</span> : null}
      </div>

      <p className={styles.messageContent}>{message.content}</p>

      {isAssistant && message.citations.length > 0 ? (
        <div className={styles.citationList}>
          {message.citations.map((citation) => (
            <CitationCard key={citation.chunkId} citation={citation} />
          ))}
        </div>
      ) : null}
    </article>
  );
}

type CitationCardProps = {
  citation: ChatCitation;
};

function CitationCard({ citation }: CitationCardProps) {
  const { t } = useI18n();

  return (
    <Link className={styles.citationCard} to={`/documents/${citation.documentId}`}>
      <div className={styles.citationHeader}>
        <span className={styles.citationFile}>{citation.fileName}</span>
        <span className={styles.citationMeta}>
          {t("chat.citation.chunk", { chunkIndex: citation.chunkIndex })}
          {citation.pageNumber ? ` - ${t("chat.citation.page", { pageNumber: citation.pageNumber })}` : ""}
        </span>
      </div>
      <p className={styles.citationSnippet}>{citation.snippet}</p>
      {citation.sectionTitle ? <span className={styles.citationSection}>{citation.sectionTitle}</span> : null}
    </Link>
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

