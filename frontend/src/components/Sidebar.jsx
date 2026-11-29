import { useTranslation } from "react-i18next";

import {
  ShieldCheck,
  LayoutDashboard,
  Monitor,
  Terminal,
  ShieldAlert,
  ClipboardList,
  Fingerprint,
  LogOut,
} from "lucide-react";

export default function Sidebar({
  page,
  setPage,
  user,
  onLogout,
  busy,
  open,
}) {
  const { t } = useTranslation();

  const menu = [
    { id: "overview", icon: LayoutDashboard },
    { id: "sessions", icon: Monitor },
    { id: "commands", icon: Terminal },
    { id: "alerts", icon: ShieldAlert },

    ...(user.role === "SuperAdmin"
      ? [{ id: "audit", icon: ClipboardList }]
      : []),

    { id: "identity", icon: Fingerprint },
  ];

  return (
    <aside
      className={`sidebar ${open ? "sidebar-open" : ""}`}
    >
      <div className="brand">
        <div className="brand-icon">
          <ShieldCheck size={30} />
        </div>

        <div>
          <h2>IrajeGuard</h2>
          <small>PAM PLATFORM</small>
        </div>
      </div>

      <div className="sidebar-label">
        WORKSPACE
      </div>

      <nav className="navigation">
        {menu.map((item) => {
          const Icon = item.icon;

          return (
            <button
              key={item.id}
              className={`nav-item ${
                page === item.id ? "selected" : ""
              }`}
              onClick={() => setPage(item.id)}
            >
              <Icon size={19} />

              {t(item.id)}
            </button>
          );
        })}
      </nav>

      <div className="sidebar-footer">
        <div className="profile">
          <div className="avatar">
            {user.displayName?.charAt(0) || "U"}
          </div>

          <div>
            <strong>{user.displayName}</strong>
            <small>{user.role}</small>
          </div>
        </div>

        <button
          className="nav-item logout-button"
          onClick={onLogout}
          disabled={busy}
        >
          <LogOut size={19} />
          {t("logout")}
        </button>

        <small>{t("demo")}</small>
      </div>
    </aside>
  );
}