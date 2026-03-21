import { NavLink, Outlet } from "react-router-dom";
import { useI18n } from "../i18n/I18nProvider";
import styles from "./AppLayout.module.css";

export function AppLayout() {
  const { language, setLanguage, t } = useI18n();

  const navItems = [
    { to: "/documents", label: t("app.nav.documents"), status: t("app.nav.live") },
    { to: "/chat", label: t("app.nav.chat"), status: t("app.nav.live") },
    { to: "/search", label: t("app.nav.search"), status: t("app.nav.live") },
    { to: "/settings", label: t("app.nav.settings"), status: t("app.nav.live") }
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
              <span>{item.label}</span>
              <span className={styles.navMeta}>{item.status}</span>
            </NavLink>
          ))}
        </nav>

        <div className={styles.languageCard}>
          <p className={styles.sidebarLabel}>{t("app.language.label")}</p>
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
          <p className={styles.sidebarLabel}>{t("app.sidebar.sliceLabel")}</p>
          <p className={styles.sidebarText}>{t("app.sidebar.sliceText")}</p>
        </div>
      </aside>

      <main className={styles.content}>
        <Outlet />
      </main>
    </div>
  );
}
