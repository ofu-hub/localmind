import { useEffect, useMemo, useRef, useState, type FormEvent } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Link, useNavigate, useParams } from "react-router-dom";
import clsx from "clsx";
import { createChatSession, getChatSession, postChatMessage, type ChatCitation, type ChatMessage } from "../../shared/api/chat";
import { listDocuments } from "../../shared/api/documents";
import { ApiError } from "../../shared/api/http";
import { formatDateTime } from "../../shared/utils/format";
import styles from "./ChatPage.module.css";

const documentSelectionPageSize = 100;
const defaultTopK = 5;

export function ChatPage() {
  const navigate = useNavigate();
  const { sessionId } = useParams();
  const queryClient = useQueryClient();
  const messagesEndRef = useRef<HTMLDivElement | null>(null);

  const [composerValue, setComposerValue] = useState("");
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
      setFlashMessage("New chat session created.");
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
      setFlashMessage("Answer generated from the current retrieval scope.");
      await queryClient.invalidateQueries({ queryKey: ["chat", "session", sessionId] });
    }
  });

  const availableDocuments = useMemo(() => documentsQuery.data?.items ?? [], [documentsQuery.data]);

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
      current.includes(documentId)
        ? current.filter((value) => value !== documentId)
        : [...current, documentId]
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

  return (
    <section className={styles.page}>
      <header className={styles.hero}>
        <div>
          <span className={styles.eyebrow}>Chat</span>
          <h2 className={styles.title}>Ask grounded questions against the document scope you actually intend.</h2>
          <p className={styles.description}>
            LocalMind chat works best when retrieval is constrained to the right source set. Keep citations visible and
            use the document selector as part of the workflow, not as an afterthought.
          </p>
        </div>

        <button
          type="button"
          className={styles.primaryAction}
          onClick={() => {
            void handleCreateSession();
          }}
          disabled={createSessionMutation.isPending}
        >
          {createSessionMutation.isPending ? "Creating..." : "New Session"}
        </button>
      </header>

      {flashMessage ? <div className={styles.flashMessage}>{flashMessage}</div> : null}
      <MutationErrorBanner error={mutationError} />

      <div className={styles.grid}>
        <aside className={styles.selectorPanel}>
          <div className={styles.panelHeader}>
            <div>
              <p className={styles.panelLabel}>Retrieval Scope</p>
              <h3 className={styles.panelTitle}>Available documents</h3>
            </div>
            <span className={styles.scopeMeta}>
              {selectedDocumentIds.length === 0 ? "Global scope" : `${selectedDocumentIds.length} selected`}
            </span>
          </div>

          <p className={styles.scopeDescription}>
            Leave the selection empty to query across all indexed documents, or narrow the scope before you ask.
          </p>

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
            <ErrorState title="Could not load document scope" detail={getErrorMessage(documentsQuery.error)} compact />
          ) : availableDocuments.length === 0 ? (
            <EmptyState
              title="No indexed documents yet"
              detail="Return to Documents and wait until at least one document reaches the Available state."
              compact
            />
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
          {!sessionId ? (
            <EmptyState
              title="No active session yet"
              detail="Create a new session to start a citation-aware conversation over your indexed documents."
            />
          ) : sessionQuery.isLoading ? (
            <LoadingState />
          ) : sessionQuery.isError ? (
            <ErrorState title="Could not load chat session" detail={getErrorMessage(sessionQuery.error)} />
          ) : !sessionQuery.data ? (
            <EmptyState title="Session not found" detail="The selected chat session is no longer available." />
          ) : (
            <>
              <div className={styles.workspaceHeader}>
                <div>
                  <p className={styles.panelLabel}>Current Session</p>
                  <h3 className={styles.panelTitle}>Citation-aware RAG workspace</h3>
                </div>
                <div className={styles.sessionMeta}>
                  <span>Created {formatDateTime(sessionQuery.data.createdAtUtc)}</span>
                  <span>Updated {formatDateTime(sessionQuery.data.updatedAtUtc)}</span>
                </div>
              </div>

              <div className={styles.messageStream}>
                {sessionQuery.data.messages.length === 0 ? (
                  <EmptyState
                    title="Your session is ready"
                    detail="Ask a focused question. If the answer should come from a specific file, narrow the scope first."
                    compact
                  />
                ) : (
                  sessionQuery.data.messages.map((message) => (
                    <MessageCard key={message.messageId} message={message} />
                  ))
                )}
                <div ref={messagesEndRef} />
              </div>

              <form className={styles.composer} onSubmit={(event) => void handleSubmit(event)}>
                <textarea
                  value={composerValue}
                  onChange={(event) => setComposerValue(event.target.value)}
                  placeholder="Ask a grounded question about the selected documents..."
                  rows={4}
                  disabled={sendMessageMutation.isPending}
                />
                <div className={styles.composerFooter}>
                  <div className={styles.composerMeta}>
                    <span>Top K: {defaultTopK}</span>
                    <span>{selectedDocumentIds.length === 0 ? "Using all indexed documents" : "Scoped to selected documents"}</span>
                  </div>
                  <button
                    type="submit"
                    className={styles.primaryAction}
                    disabled={sendMessageMutation.isPending || !composerValue.trim() || !sessionId}
                  >
                    {sendMessageMutation.isPending ? "Thinking..." : "Send Message"}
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
  const isAssistant = message.role === 2;

  return (
    <article className={clsx(styles.messageCard, isAssistant ? styles.assistantMessage : styles.userMessage)}>
      <div className={styles.messageHeader}>
        <div>
          <span className={styles.messageRole}>{isAssistant ? "Assistant" : "You"}</span>
          <span className={styles.messageTimestamp}>{formatDateTime(message.createdAtUtc)}</span>
        </div>
        {isAssistant && message.provider && message.model ? (
          <span className={styles.modelMeta}>
            {message.provider} - {message.model}
          </span>
        ) : null}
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
  return (
    <Link className={styles.citationCard} to={`/documents/${citation.documentId}`}>
      <div className={styles.citationHeader}>
        <span className={styles.citationFile}>{citation.fileName}</span>
        <span className={styles.citationMeta}>
          Chunk {citation.chunkIndex}
          {citation.pageNumber ? ` - Page ${citation.pageNumber}` : ""}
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
