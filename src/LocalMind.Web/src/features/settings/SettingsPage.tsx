import { useEffect, useState, type FormEvent } from "react";
import { useMutation, useQuery } from "@tanstack/react-query";
import clsx from "clsx";
import { ApiError } from "../../shared/api/http";
import { useI18n } from "../../shared/i18n/I18nProvider";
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
  const { locale, t } = useI18n();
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
      setFlashMessage(t("settings.flash.saved"));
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
        <div className={styles.heroContent}>
          <span className={styles.eyebrow}>{t("settings.eyebrow")}</span>
          <h2 className={styles.title}>{t("settings.title")}</h2>
          <p className={styles.heroMeta}>{t("settings.description")}</p>
        </div>
      </header>

      {flashMessage ? <div className={styles.flashMessage}>{flashMessage}</div> : null}
      <MutationErrorBanner error={saveMutation.error ?? (settingsQuery.isError ? settingsQuery.error : null)} />

      {settingsQuery.isLoading ? (
        <LoadingState />
      ) : settingsQuery.isError ? (
        <ErrorState title={t("settings.error.title")} detail={getErrorMessage(settingsQuery.error, t)} />
      ) : !settingsQuery.data ? (
        <EmptyState title={t("settings.empty.title")} detail={t("settings.empty.detail")} />
      ) : (
        <div className={styles.grid}>
          <form className={styles.formCard} onSubmit={(event) => void handleSubmit(event)}>
            <div className={styles.providerTabs}>
              <button type="button" className={clsx(styles.providerTab, styles.providerTabActive)}>
                {t("settings.provider.local")}
              </button>
              <button type="button" className={styles.providerTab} disabled>
                {t("settings.provider.cloud")}
              </button>
            </div>

            <div className={styles.formHeader}>
              <div>
                <p className={styles.panelLabel}>{t("settings.form.label")}</p>
                <h3 className={styles.panelTitle}>{t("settings.form.title")}</h3>
              </div>
              <span className={styles.persistedBadge}>
                {settingsQuery.data.isPersisted ? t("settings.form.persisted") : t("settings.form.default")}
              </span>
            </div>

            <section className={styles.settingsSection}>
              <div className={styles.sectionIntro}>
                <h4>{t("settings.section.chatTitle")}</h4>
                <p>{t("settings.section.chatDetail")}</p>
              </div>
              <div className={styles.sectionBody}>
                <div className={styles.formGrid}>
                  <label className={styles.field}>
                    <span>{t("settings.form.chatProvider")}</span>
                    <input
                      value={formState.chatProvider}
                      onChange={(event) => setFormState((current) => ({ ...current, chatProvider: event.target.value }))}
                      placeholder="ollama"
                    />
                  </label>

                  <label className={styles.field}>
                    <span>{t("settings.form.chatModel")}</span>
                    <input
                      value={formState.chatModel}
                      onChange={(event) => setFormState((current) => ({ ...current, chatModel: event.target.value }))}
                      placeholder="qwen2.5:7b-instruct"
                    />
                  </label>
                </div>
              </div>
            </section>

            <section className={styles.settingsSection}>
              <div className={styles.sectionIntro}>
                <h4>{t("settings.section.embeddingTitle")}</h4>
                <p>{t("settings.section.embeddingDetail")}</p>
              </div>
              <div className={styles.sectionBody}>
                <div className={styles.formGrid}>
                  <label className={styles.field}>
                    <span>{t("settings.form.embeddingProvider")}</span>
                    <input
                      value={formState.embeddingProvider}
                      onChange={(event) => setFormState((current) => ({ ...current, embeddingProvider: event.target.value }))}
                      placeholder="ollama"
                    />
                  </label>

                  <label className={styles.field}>
                    <span>{t("settings.form.embeddingModel")}</span>
                    <input
                      value={formState.embeddingModel}
                      onChange={(event) => setFormState((current) => ({ ...current, embeddingModel: event.target.value }))}
                      placeholder="nomic-embed-text"
                    />
                  </label>
                </div>

                <div className={clsx(styles.warningCard, embeddingChanged && styles.warningCardActive)}>
                  <h4>{t("settings.form.warningTitle")}</h4>
                  <p>{t("settings.form.warningDetail")}</p>
                </div>
              </div>
            </section>

            <div className={styles.formFooter}>
              <div className={styles.formMeta}>
                <span>
                  {t("settings.form.lastUpdated", {
                    value: settingsQuery.data.updatedAtUtc ? formatDateTime(settingsQuery.data.updatedAtUtc, locale) : t("settings.form.notPersisted")
                  })}
                </span>
              </div>
              <button type="submit" className={styles.primaryAction} disabled={saveMutation.isPending}>
                {saveMutation.isPending ? t("settings.form.saving") : t("settings.form.save")}
              </button>
            </div>
          </form>

          <aside className={styles.infoCard}>
            <p className={styles.panelLabel}>{t("settings.notes.label")}</p>
            <h3 className={styles.panelTitle}>{t("settings.notes.title")}</h3>
            <ul className={styles.noteList}>
              <li>{t("settings.notes.item1")}</li>
              <li>{t("settings.notes.item2")}</li>
              <li>{t("settings.notes.item3")}</li>
              <li>{t("settings.notes.item4")}</li>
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
