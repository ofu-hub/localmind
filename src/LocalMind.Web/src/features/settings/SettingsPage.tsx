import { useEffect, useState, type FormEvent } from "react";
import { useMutation, useQuery } from "@tanstack/react-query";
import clsx from "clsx";
import { ApiError } from "../../shared/api/http";
import { getAiSettings, updateAiSettings, type AiSettings } from "../../shared/api/settings";
import { formatDateTime } from "../../shared/utils/format";
import styles from "./SettingsPage.module.css";

type SettingsFormState = {
  chatProvider: string;
  chatModel: string;
  embeddingProvider: string;
  embeddingModel: string;
};

export function SettingsPage() {
  const [formState, setFormState] = useState<SettingsFormState>({
    chatProvider: "",
    chatModel: "",
    embeddingProvider: "",
    embeddingModel: ""
  });
  const [flashMessage, setFlashMessage] = useState<string | null>(null);

  const settingsQuery = useQuery({
    queryKey: ["settings", "ai"],
    queryFn: getAiSettings
  });

  useEffect(() => {
    if (settingsQuery.data) {
      setFormState(mapToFormState(settingsQuery.data));
    }
  }, [settingsQuery.data]);

  const saveMutation = useMutation({
    mutationFn: () => updateAiSettings(formState),
    onSuccess: (response) => {
      setFlashMessage("AI settings saved. Reindex documents if you changed the embedding model.");
      setFormState(mapToFormState(response));
    }
  });

  const embeddingChanged =
    settingsQuery.data &&
    settingsQuery.data.embeddingProvider.trim() === formState.embeddingProvider.trim() &&
    settingsQuery.data.embeddingModel.trim() === formState.embeddingModel.trim()
      ? false
      : Boolean(settingsQuery.data);

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setFlashMessage(null);
    saveMutation.reset();
    await saveMutation.mutateAsync().catch(() => undefined);
  };

  return (
    <section className={styles.page}>
      <header className={styles.hero}>
        <div>
          <span className={styles.eyebrow}>Settings</span>
          <h2 className={styles.title}>Keep the model baseline explicit and operationally legible.</h2>
          <p className={styles.description}>
            Settings remain intentionally small in the MVP. The important part is making current provider and model
            choices visible, editable, and tied to reindex expectations.
          </p>
        </div>
      </header>

      {flashMessage ? <div className={styles.flashMessage}>{flashMessage}</div> : null}
      <MutationErrorBanner error={saveMutation.error ?? (settingsQuery.isError ? settingsQuery.error : null)} />

      {settingsQuery.isLoading ? (
        <LoadingState />
      ) : settingsQuery.isError ? (
        <ErrorState title="Could not load AI settings" detail={getErrorMessage(settingsQuery.error)} />
      ) : !settingsQuery.data ? (
        <EmptyState title="No settings available" detail="The API did not return an AI settings payload." />
      ) : (
        <div className={styles.grid}>
          <form className={styles.formCard} onSubmit={(event) => void handleSubmit(event)}>
            <div className={styles.formHeader}>
              <div>
                <p className={styles.panelLabel}>Current AI Baseline</p>
                <h3 className={styles.panelTitle}>Provider and model selection</h3>
              </div>
              <span className={styles.persistedBadge}>
                {settingsQuery.data.isPersisted ? "Persisted override" : "Config-backed default"}
              </span>
            </div>

            <div className={styles.formGrid}>
              <label className={styles.field}>
                <span>Chat provider</span>
                <input
                  value={formState.chatProvider}
                  onChange={(event) => setFormState((current) => ({ ...current, chatProvider: event.target.value }))}
                  placeholder="ollama"
                />
              </label>

              <label className={styles.field}>
                <span>Chat model</span>
                <input
                  value={formState.chatModel}
                  onChange={(event) => setFormState((current) => ({ ...current, chatModel: event.target.value }))}
                  placeholder="qwen2.5:7b-instruct"
                />
              </label>

              <label className={styles.field}>
                <span>Embedding provider</span>
                <input
                  value={formState.embeddingProvider}
                  onChange={(event) => setFormState((current) => ({ ...current, embeddingProvider: event.target.value }))}
                  placeholder="ollama"
                />
              </label>

              <label className={styles.field}>
                <span>Embedding model</span>
                <input
                  value={formState.embeddingModel}
                  onChange={(event) => setFormState((current) => ({ ...current, embeddingModel: event.target.value }))}
                  placeholder="nomic-embed-text"
                />
              </label>
            </div>

            <div className={clsx(styles.warningCard, embeddingChanged && styles.warningCardActive)}>
              <h4>Reindex implication</h4>
              <p>
                Changing the embedding provider or model does not rebuild existing vectors automatically. Reindex the
                affected documents after saving if you want retrieval and chat to use the new embedding baseline.
              </p>
            </div>

            <div className={styles.formFooter}>
              <div className={styles.formMeta}>
                <span>Last updated {settingsQuery.data.updatedAtUtc ? formatDateTime(settingsQuery.data.updatedAtUtc) : "Not persisted yet"}</span>
              </div>
              <button type="submit" className={styles.primaryAction} disabled={saveMutation.isPending}>
                {saveMutation.isPending ? "Saving..." : "Save Settings"}
              </button>
            </div>
          </form>

          <aside className={styles.infoCard}>
            <p className={styles.panelLabel}>Operational Notes</p>
            <h3 className={styles.panelTitle}>What these settings actually change</h3>
            <ul className={styles.noteList}>
              <li>Chat provider and model affect future assistant answers only.</li>
              <li>Embedding provider and model affect future query vectors and any reindexed document chunks.</li>
              <li>Existing vectors remain as-is until documents are explicitly reindexed.</li>
              <li>The MVP keeps settings operator-focused; advanced health checks and cloud onboarding stay out of scope.</li>
            </ul>
          </aside>
        </div>
      )}
    </section>
  );
}

function mapToFormState(settings: AiSettings): SettingsFormState {
  return {
    chatProvider: settings.chatProvider,
    chatModel: settings.chatModel,
    embeddingProvider: settings.embeddingProvider,
    embeddingModel: settings.embeddingModel
  };
}

type EmptyStateProps = {
  title: string;
  detail: string;
};

function EmptyState({ title, detail }: EmptyStateProps) {
  return (
    <div className={styles.stateCard}>
      <h4>{title}</h4>
      <p>{detail}</p>
    </div>
  );
}

type ErrorStateProps = {
  title: string;
  detail: string;
};

function ErrorState({ title, detail }: ErrorStateProps) {
  return (
    <div className={clsx(styles.stateCard, styles.stateError)}>
      <h4>{title}</h4>
      <p>{detail}</p>
    </div>
  );
}

function LoadingState() {
  return (
    <div className={styles.stateCard}>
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
