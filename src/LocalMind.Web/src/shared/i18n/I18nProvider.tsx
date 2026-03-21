import { createContext, useContext, useEffect, useMemo, useState, type ReactNode } from "react";
import {
  appLocaleByLanguage,
  getInitialLanguage,
  languageStorageKey,
  translate,
  type AppLanguage,
  type TranslationKey
} from "./translations";

type TranslateValues = Record<string, string | number>;

type I18nContextValue = {
  language: AppLanguage;
  locale: string;
  setLanguage: (language: AppLanguage) => void;
  t: (key: TranslationKey, values?: TranslateValues) => string;
};

const I18nContext = createContext<I18nContextValue | null>(null);

type I18nProviderProps = {
  children: ReactNode;
};

export function I18nProvider({ children }: I18nProviderProps) {
  const [language, setLanguage] = useState<AppLanguage>(() => getInitialLanguage());

  useEffect(() => {
    window.localStorage.setItem(languageStorageKey, language);
    document.documentElement.lang = language;
  }, [language]);

  const value = useMemo<I18nContextValue>(
    () => ({
      language,
      locale: appLocaleByLanguage[language],
      setLanguage,
      t: (key, values) => translate(language, key, values)
    }),
    [language]
  );

  return <I18nContext.Provider value={value}>{children}</I18nContext.Provider>;
}

export function useI18n(): I18nContextValue {
  const context = useContext(I18nContext);
  if (!context) {
    throw new Error("useI18n must be used within an I18nProvider.");
  }

  return context;
}
