import { NavLink, Outlet } from "react-router-dom";
import styles from "./AppLayout.module.css";

const navItems = [
  { to: "/documents", label: "Documents", status: "Live" },
  { to: "/chat", label: "Chat", status: "Live" },
  { to: "/search", label: "Search", status: "Live" },
  { to: "/settings", label: "Settings", status: "Live" }
];

export function AppLayout() {
  return (
    <div className={styles.shell}>
      <aside className={styles.sidebar}>
        <div className={styles.brand}>
          <span className={styles.brandBadge}>LM</span>
          <div>
            <h1 className={styles.brandTitle}>LocalMind</h1>
            <p className={styles.brandSubtitle}>Private document intelligence</p>
          </div>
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

        <div className={styles.sidebarFooter}>
          <p className={styles.sidebarLabel}>Current Slice</p>
          <p className={styles.sidebarText}>Documents, chat, retrieval inspection, and AI settings over the live LocalMind API.</p>
        </div>
      </aside>

      <main className={styles.content}>
        <Outlet />
      </main>
    </div>
  );
}
