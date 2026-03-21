import { NavLink, Outlet } from "react-router-dom";
import { useI18n } from "../i18n/I18nProvider";
import styles from "./AppLayout.module.css";

export function AppLayout() {
  const { language, setLanguage, t } = useI18n();

  const navItems = [
    { to: "/documents", label: t("app.nav.documents"), icon: <DocumentIcon /> },
    { to: "/chat", label: t("app.nav.chat"), icon: <ChatIcon /> },
    { to: "/search", label: t("app.nav.search"), icon: <SearchIcon /> },
    { to: "/settings", label: t("app.nav.settings"), icon: <SettingsIcon /> }
  ];

  return (
    <div className={styles.shell}>
      <aside className={styles.sidebar}>
        <div className={styles.brand}>
          <img className={styles.brandLogo} src="/localmind-logo-v1.svg" alt="LocalMind" />
          <p className={styles.brandSubtitle}>{t("app.brand.subtitle")}</p>
        </div>

        <nav className={styles.nav}>
          {navItems.map((item) => (
            <NavLink
              key={item.to}
              to={item.to}
              className={({ isActive }) => `${styles.navLink} ${isActive ? styles.navLinkActive : ""}`}
            >
              <span className={styles.navIcon}>{item.icon}</span>
              <span>{item.label}</span>
            </NavLink>
          ))}
        </nav>

        <div className={styles.languageCard}>
          <div className={styles.sidebarCardHeader}>
            <span className={styles.sidebarCardIcon}>
              <LanguageIcon />
            </span>
            <p className={styles.sidebarLabel}>{t("app.language.label")}</p>
          </div>
          <div className={styles.languageSwitch}>
            <button
              type="button"
              className={`${styles.languageButton} ${language === "en" ? styles.languageButtonActive : ""}`}
              onClick={() => setLanguage("en")}
            >
              {t("app.language.en")}
            </button>
            <button
              type="button"
              className={`${styles.languageButton} ${language === "ru" ? styles.languageButtonActive : ""}`}
              onClick={() => setLanguage("ru")}
            >
              {t("app.language.ru")}
            </button>
          </div>
        </div>

        <div className={styles.sidebarFooter}>
          <div className={styles.sidebarCardHeader}>
            <span className={styles.sidebarCardIcon}>
              <InfoIcon />
            </span>
            <p className={styles.sidebarLabel}>{t("app.sidebar.sliceLabel")}</p>
          </div>
          <p className={styles.sidebarText}>{t("app.sidebar.sliceText")}</p>
        </div>
      </aside>

      <main className={styles.content}>
        <Outlet />
      </main>
    </div>
  );
}

function DocumentIcon() {
  return (
    <svg viewBox="0 0 24 24" aria-hidden="true">
      <path d="M8 3.75h6.2l4.05 4.05V19.5A1.75 1.75 0 0 1 16.5 21h-9A1.75 1.75 0 0 1 5.75 19.5v-14A1.75 1.75 0 0 1 7.5 3.75Z" />
      <path d="M14 3.9v3.85h3.85" />
    </svg>
  );
}

function ChatIcon() {
  return (
    <svg viewBox="0 0 24 24" aria-hidden="true">
      <path d="M6.75 18.25 4.5 20v-3.1A6.75 6.75 0 0 1 3.75 9a6.75 6.75 0 0 1 6.75-6h3a6.75 6.75 0 0 1 0 13.5H9.25l-2.5 1.75Z" />
    </svg>
  );
}

function SearchIcon() {
  return (
    <svg viewBox="0 0 24 24" aria-hidden="true">
      <circle cx="10.5" cy="10.5" r="5.75" />
      <path d="m15 15 4.25 4.25" />
    </svg>
  );
}

function SettingsIcon() {
  return (
    <svg viewBox="0 0 24 24" aria-hidden="true">
      <path d="m12 3 1.2 2.35 2.63.43-.94 2.5 1.84 1.92-1.84 1.92.94 2.5-2.63.43L12 19l-1.2-2.35-2.63-.43.94-2.5-1.84-1.92 1.84-1.92-.94-2.5 2.63-.43L12 3Z" />
      <circle cx="12" cy="12" r="2.7" />
    </svg>
  );
}

function LanguageIcon() {
  return (
    <svg viewBox="0 0 24 24" aria-hidden="true">
      <path d="M4.75 12h14.5" />
      <path d="M12 4.75c2.5 2.3 3.75 4.72 3.75 7.25S14.5 16.95 12 19.25C9.5 16.95 8.25 14.53 8.25 12S9.5 7.05 12 4.75Z" />
      <circle cx="12" cy="12" r="8.25" />
    </svg>
  );
}

function InfoIcon() {
  return (
    <svg viewBox="0 0 24 24" aria-hidden="true">
      <circle cx="12" cy="12" r="8.25" />
      <path d="M12 10.25v5" />
      <circle cx="12" cy="7.4" r="0.6" fill="currentColor" stroke="none" />
    </svg>
  );
}
