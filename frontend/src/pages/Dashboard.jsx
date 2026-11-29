import {
  useState,
  useEffect,
  useCallback,
  useRef,
} from "react";

import {
  useDispatch,
  useSelector,
} from "react-redux";

import { useTranslation } from "react-i18next";

import {
  Monitor,
  ShieldAlert,
  Terminal,
  Activity,
  RefreshCw,
  Server,
  Plus,
  Fingerprint,
  ShieldCheck,
  Menu,
} from "lucide-react";

import Sidebar from "../components/Sidebar";

import RiskDetails, {
  RiskBadge,
  riskLevel,
} from "../components/RiskDetails";

import {
  api,
  formatDate,
  parseUtc,
} from "../services/api";

import {
  createMonitoringConnection,
} from "../services/signalr";

import {
  clearSession,
  setDashboardData,
  setConnectionStatus,
} from "../redux/store";

// Reusable KPI card
function StatCard({
  title,
  value,
  icon: Icon,
  color,
}) {
  return (
    <div className="stat-card">
      <div className={`stat-icon ${color}`}>
        <Icon size={24} />
      </div>

      <span>{title}</span>

      <strong>{value}</strong>
    </div>
  );
}

// Reusable empty state
function EmptyState() {
  const { t } = useTranslation();

  return (
    <div className="empty-state">
      <Activity size={32} />

      <p>{t("empty")}</p>
    </div>
  );
}

// Reusable command history table
function CommandTable({
  items,
  onInspect,
  locale,
}) {
  const { t } = useTranslation();

  if (!items.length) {
    return <EmptyState />;
  }

  return (
    <div className="table-wrapper">
      <table>
        <thead>
          <tr>
            <th>ID</th>
            <th>{t("session")}</th>
            <th>{t("command")}</th>
            <th>{t("risk")}</th>
            <th>{t("time")}</th>
            <th>{t("actions")}</th>
          </tr>
        </thead>

        <tbody>
          {items.map((item) => (
            <tr key={item.id}>
              <td>#{item.id}</td>

              <td>#{item.sessionId}</td>

              <td>
                <code>{item.command}</code>
              </td>

              <td>
                <RiskBadge score={item.risk} />
              </td>

              <td>
                {formatDate(
                  item.createdAt,
                  locale
                )}
              </td>

              <td>
                <button
                  className="button secondary small"
                  onClick={() => onInspect(item)}
                >
                  {t("inspect")}
                </button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

export default function Dashboard() {
  const dispatch = useDispatch();

  const { t, i18n } = useTranslation();

  const {
    user,
    sessions,
    commands,
    alerts,
    audit,
    targets,
    connectionStatus,
  } = useSelector((state) => state.pam);

  const isAdmin = user.role === "SuperAdmin";

  const locale = {
    en: "en-IN",
    hi: "hi-IN",
    mr: "mr-IN",
  }[i18n.language] || "en-IN";

  const [page, setPage] = useState("overview");

  const [target, setTarget] = useState("");

  const [reason, setReason] = useState("");

  const [selectedSession, setSelectedSession] =
    useState("");

  const [command, setCommand] = useState("");

  const [selectedRisk, setSelectedRisk] =
    useState(null);

  const [error, setError] = useState("");

  const [success, setSuccess] = useState("");

  const [busy, setBusy] = useState(false);

  const [loading, setLoading] = useState(true);

  const [mobileMenu, setMobileMenu] =
    useState(false);

  const [now, setNow] = useState(Date.now());

  const mounted = useRef(false);

  const requestNumber = useRef(0);

  // Calculate valid active sessions
  const activeSessions = sessions.filter(
    (session) => {
      const expiry = parseUtc(
        session.expiresAt
      );

      return (
        session.status === "Active" &&
        expiry &&
        expiry.getTime() > now
      );
    }
  );

  // Only session owners can analyze commands
  const ownActiveSessions =
    activeSessions.filter(
      (session) =>
        session.userId === user.id
    );

  const chosenSession =
    ownActiveSessions.some(
      (session) =>
        String(session.id) === selectedSession
    )
      ? selectedSession
      : String(
          ownActiveSessions[0]?.id || ""
        );

  // Refresh dashboard from MySQL through REST APIs
  const refresh = useCallback(async () => {
    const requestId = ++requestNumber.current;

    try {
      const [
        sessionData,
        commandData,
        targetData,
        auditData,
      ] = await Promise.all([
        api.getSessions(),
        api.getCommands(),
        api.getTargets(),

        isAdmin
          ? api.getAudit()
          : Promise.resolve([]),
      ]);

      if (
        !mounted.current ||
        requestId !== requestNumber.current
      ) {
        return;
      }

      dispatch(
        setDashboardData({
          sessions: sessionData,
          commands: commandData,
          targets: targetData,
          audit: auditData,
        })
      );

      setLoading(false);
    } catch (err) {
      if (
        !mounted.current ||
        requestId !== requestNumber.current
      ) {
        return;
      }

      if (err.status === 401) {
        dispatch(clearSession());
        return;
      }

      setError(err.message);
      setLoading(false);
    }
  }, [dispatch, isAdmin]);

  // Initialize SignalR and background synchronization
  useEffect(() => {
    mounted.current = true;

    let disposed = false;

    let refreshTimer = null;

    function scheduleRefresh() {
      if (disposed) return;

      clearTimeout(refreshTimer);

      refreshTimer = setTimeout(
        refresh,
        150
      );
    }

    const onStatus = (status) => {
      if (!disposed) {
        dispatch(
          setConnectionStatus(status)
        );
      }
    };

    const connection =
      createMonitoringConnection(
        scheduleRefresh,
        onStatus
      );

    async function connect() {
      if (
        disposed ||
        connection.state !== "Disconnected"
      ) {
        return;
      }

      try {
        onStatus("Reconnecting");

        await connection.start();

        if (disposed) {
          await connection.stop();
          return;
        }

        onStatus("Connected");

        refresh();
      } catch {
        onStatus("Disconnected");
      }
    }

    refresh();

    connect();

    const pollingTimer = setInterval(
      refresh,
      15000
    );

    const retryTimer = setInterval(
      connect,
      15000
    );

    const clockTimer = setInterval(
      () => setNow(Date.now()),
      1000
    );

    // Cleanup on logout
    return () => {
      disposed = true;

      mounted.current = false;

      requestNumber.current++;

      clearTimeout(refreshTimer);

      clearInterval(pollingTimer);

      clearInterval(retryTimer);

      clearInterval(clockTimer);

      connection.stop().catch(() => {});
    };
  }, [dispatch, refresh]);

  // Common API operation handler
  async function perform(action) {
    if (busy) return;

    setBusy(true);
    setError("");
    setSuccess("");

    try {
      await action();

      await refresh();
    } catch (err) {
      if (err.status === 401) {
        dispatch(clearSession());
      } else {
        setError(
          `${err.status || ""} ${err.message}`.trim()
        );
      }
    } finally {
      if (mounted.current) {
        setBusy(false);
      }
    }
  }

  // Start JIT access session
  function handleStartSession(event) {
    event.preventDefault();

    perform(async () => {
      const session =
        await api.startSession(
          target,
          reason
        );

      setSelectedSession(String(session.id));

      setTarget("");
      setReason("");

      setSuccess(t("sessionStarted"));
    });
  }

  // Administrator session termination
  function handleTerminate(id) {
    if (
      !window.confirm(t("confirmTerminate"))
    ) {
      return;
    }

    perform(async () => {
      await api.terminateSession(id);

      setSuccess(t("sessionTerminated"));
    });
  }

  // Analyze simulated command
  function handleAnalyze(event) {
    event.preventDefault();

    if (!chosenSession) {
      setError(t("noActive"));
      return;
    }

    perform(async () => {
      const result =
        await api.analyzeCommand(
          chosenSession,
          command
        );

      setSelectedRisk(result);

      setCommand("");

      setSuccess(t("commandAnalyzed"));
    });
  }

  // Demonstrate backend RBAC restriction
  function handleRbacCheck() {
    perform(async () => {
      await api.checkAdmin();

      setSuccess(t("rbacAllowed"));
    });
  }

  // Logout
  async function handleLogout() {
    if (busy) return;

    setBusy(true);

    try {
      await api.logout();

      dispatch(clearSession());
    } catch (err) {
      if (err.status === 401) {
        dispatch(clearSession());
      } else {
        setError(err.message);
      }
    } finally {
      if (mounted.current) {
        setBusy(false);
      }
    }
  }

  // Navigation
  function navigate(nextPage) {
    setPage(nextPage);
    setMobileMenu(false);
    setError("");
    setSuccess("");
    setSelectedRisk(null);
  }

  // Effective session status
  function getStatus(session) {
    const expiry = parseUtc(
      session.expiresAt
    );

    if (
      session.status === "Active" &&
      expiry &&
      expiry.getTime() <= now
    ) {
      return "Expired";
    }

    return session.status;
  }

  // Session countdown
  function countdown(session) {
    const expiry = parseUtc(
      session.expiresAt
    );

    if (
      getStatus(session) !== "Active" ||
      !expiry
    ) {
      return "—";
    }

    const seconds = Math.max(
      0,
      Math.ceil(
        (expiry.getTime() - now) / 1000
      )
    );

    return `${Math.floor(seconds / 60)}:${String(
      seconds % 60
    ).padStart(2, "0")}`;
  }

  // Risk distribution based on real command logs
  const distribution = [
    {
      level: "Low",
      color: "#34d399",
    },
    {
      level: "Medium",
      color: "#fbbf24",
    },
    {
      level: "High",
      color: "#f87171",
    },
  ].map((item) => ({
    ...item,

    count: commands.filter(
      (cmd) =>
        riskLevel(cmd.risk) === item.level
    ).length,
  }));

  return (
    <div className="dashboard-layout">
      {mobileMenu && (
        <button
          className="mobile-overlay"
          onClick={() => setMobileMenu(false)}
          aria-label={t("close")}
        />
      )}

      <Sidebar
        page={page}
        setPage={navigate}
        user={user}
        onLogout={handleLogout}
        busy={busy}
        open={mobileMenu}
      />

      <main className="main-content">
        {/* Header */}

        <header className="topbar">
          <div className="topbar-left">
            <button
              className="icon-button mobile-menu"
              onClick={() =>
                setMobileMenu(!mobileMenu)
              }
              aria-label="Menu"
            >
              <Menu size={24} />
            </button>

            <div>
              <h3>{t("securityCenter")}</h3>

              <small>
                {t("welcome")},{" "}
                {user.displayName}
              </small>
            </div>
          </div>

          <div className="topbar-actions">
            <div
              className={`connection-status ${
                connectionStatus === "Connected"
                  ? "online"
                  : ""
              }`}
            >
              <span className="status-dot" />

              {t(connectionStatus)}
            </div>

            <div className="language-switch">
              {["en", "hi", "mr"].map(
                (language) => (
                  <button
                    key={language}
                    className={
                      i18n.language === language
                        ? "language-active"
                        : ""
                    }
                    onClick={() =>
                      i18n.changeLanguage(language)
                    }
                  >
                    {language.toUpperCase()}
                  </button>
                )
              )}
            </div>

            <button
              className="icon-button"
              onClick={refresh}
              title={t("refresh")}
              aria-label={t("refresh")}
            >
              <RefreshCw size={21} />
            </button>
          </div>
        </header>

        <section className="page-content">
          <div className="page-heading">
            <div>
              <span className="eyebrow">
                IRAJEGUARD / PAM
              </span>

              <h1>{t(page)}</h1>
            </div>

            <span className="badge role-badge">
              <ShieldCheck size={16} />

              {user.role}
            </span>
          </div>

          {error && (
            <div
              className="message error-message"
              role="alert"
            >
              {error}
            </div>
          )}

          {success && (
            <div
              className="message success-message"
              role="status"
            >
              {success}
            </div>
          )}

          {loading && (
            <div className="message">
              {t("loading")}
            </div>
          )}

          {/* ==========================
              OVERVIEW PAGE
          =========================== */}

          {page === "overview" && (
            <>
              <div className="stats-grid">
                <StatCard
                  title={t("activeSessions")}
                  value={activeSessions.length}
                  icon={Monitor}
                  color="blue"
                />

                <StatCard
                  title={t("highRisk")}
                  value={alerts.length}
                  icon={ShieldAlert}
                  color="red"
                />

                <StatCard
                  title={t("analyzed")}
                  value={commands.length}
                  icon={Terminal}
                  color="purple"
                />

                <StatCard
                  title={
                    isAdmin
                      ? t("auditEvents")
                      : t("mySessions")
                  }
                  value={
                    isAdmin
                      ? audit.length
                      : sessions.length
                  }
                  icon={Activity}
                  color="green"
                />
              </div>

              <div className="dashboard-grid">
                <div className="panel">
                  <h3>{t("distribution")}</h3>

                  {distribution.map((item) => (
                    <div
                      className="contribution"
                      key={item.level}
                    >
                      <div className="contribution-label">
                        <span>{t(item.level)}</span>

                        <strong>{item.count}</strong>
                      </div>

                      <div className="progress-track">
                        <div
                          style={{
                            width: `${
                              commands.length
                                ? (item.count /
                                    commands.length) *
                                  100
                                : 0
                            }%`,

                            background: item.color,
                          }}
                        />
                      </div>
                    </div>
                  ))}
                </div>

                <div className="panel">
                  <h3>
                    <ShieldAlert size={21} />

                    {t("highRisk")}
                  </h3>

                  {!alerts.length && (
                    <EmptyState />
                  )}

                  {alerts
                    .slice(0, 3)
                    .map((item) => (
                      <button
                        className="alert-item"
                        key={item.id}
                        onClick={() =>
                          setSelectedRisk(item)
                        }
                      >
                        <ShieldAlert size={22} />

                        <div>
                          <strong>
                            {item.command}
                          </strong>

                          <small>
                            Session #{item.sessionId}
                          </small>
                        </div>

                        <RiskBadge
                          score={item.risk}
                        />
                      </button>
                    ))}
                </div>
              </div>

              <div className="panel">
                <h3>{t("latest")}</h3>

                <CommandTable
                  items={commands.slice(0, 5)}
                  onInspect={setSelectedRisk}
                  locale={locale}
                />
              </div>
            </>
          )}

          {/* ==========================
              SESSION MANAGEMENT PAGE
          =========================== */}

          {page === "sessions" && (
            <>
              <div className="panel">
                <h3>
                  <Plus size={21} />

                  {t("newSession")}
                </h3>

                <form
                  className="session-form"
                  onSubmit={handleStartSession}
                >
                  <div>
                    <label htmlFor="target">
                      {t("target")}
                    </label>

                    <select
                      id="target"
                      value={target}
                      onChange={(event) =>
                        setTarget(event.target.value)
                      }
                      required
                    >
                      <option value="">
                        {t("selectTarget")}
                      </option>

                      {targets.map((item) => (
                        <option
                          key={item}
                          value={item}
                        >
                          {item}
                        </option>
                      ))}
                    </select>
                  </div>

                  <div>
                    <label htmlFor="reason">
                      {t("reason")}
                    </label>

                    <textarea
                      id="reason"
                      rows={3}
                      value={reason}
                      onChange={(event) =>
                        setReason(event.target.value)
                      }
                      minLength={5}
                      maxLength={500}
                      required
                    />
                  </div>

                  <button
                    className="button primary"
                    type="submit"
                    disabled={busy}
                  >
                    <Plus size={18} />

                    {t("start")}
                  </button>
                </form>
              </div>

              <div className="panel">
                <h3>{t("sessions")}</h3>

                {!sessions.length ? (
                  <EmptyState />
                ) : (
                  <div className="table-wrapper">
                    <table>
                      <thead>
                        <tr>
                          <th>ID</th>
                          <th>{t("user")}</th>
                          <th>{t("target")}</th>
                          <th>{t("reason")}</th>
                          <th>{t("status")}</th>
                          <th>{t("risk")}</th>
                          <th>{t("expiry")}</th>
                          <th>{t("actions")}</th>
                        </tr>
                      </thead>

                      <tbody>
                        {sessions.map((session) => {
                          const status =
                            getStatus(session);

                          return (
                            <tr key={session.id}>
                              <td>#{session.id}</td>

                              <td>
                                {session.username ||
                                  session.userId}
                              </td>

                              <td>
                                <div className="server-name">
                                  <Server size={16} />

                                  {session.target}
                                </div>
                              </td>

                              <td>
                                {session.reason}
                              </td>

                              <td>
                                <span
                                  className={`badge status-${status.toLowerCase()}`}
                                >
                                  {t(status)}
                                </span>
                              </td>

                              <td>
                                <RiskBadge
                                  score={session.risk}
                                />
                              </td>

                              <td>
                                {formatDate(
                                  session.expiresAt,
                                  locale
                                )}

                                <small className="countdown">
                                  {countdown(session)}
                                </small>
                              </td>

                              <td>
                                {isAdmin &&
                                status === "Active" ? (
                                  <button
                                    className="button danger small"
                                    disabled={busy}
                                    onClick={() =>
                                      handleTerminate(
                                        session.id
                                      )
                                    }
                                  >
                                    {t("terminate")}
                                  </button>
                                ) : (
                                  "—"
                                )}
                              </td>
                            </tr>
                          );
                        })}
                      </tbody>
                    </table>
                  </div>
                )}
              </div>

              {!isAdmin && (
                <div className="panel">
                  <button
                    className="button secondary"
                    onClick={handleRbacCheck}
                    disabled={busy}
                  >
                    <ShieldCheck size={18} />

                    {t("testRbac")}
                  </button>
                </div>
              )}
            </>
          )}

          {/* ==========================
              COMMAND TERMINAL PAGE
          =========================== */}

          {page === "commands" && (
            <>
              <div className="panel">
                <h3>
                  <Terminal size={22} />

                  {t("terminal")}
                </h3>

                <p className="muted">
                  {t("simulation")}
                </p>

                <form
                  className="terminal-form"
                  onSubmit={handleAnalyze}
                >
                  <label htmlFor="session">
                    {t("selectSession")}
                  </label>

                  <select
                    id="session"
                    value={chosenSession}
                    onChange={(event) =>
                      setSelectedSession(
                        event.target.value
                      )
                    }
                    required
                  >
                    <option value="">
                      {t("selectSession")}
                    </option>

                    {ownActiveSessions.map(
                      (session) => (
                        <option
                          key={session.id}
                          value={String(session.id)}
                        >
                          #{session.id} —{" "}
                          {session.target}
                        </option>
                      )
                    )}
                  </select>

                  {!ownActiveSessions.length && (
                    <p className="muted">
                      {t("noActive")}
                    </p>
                  )}

                  <div className="terminal-input">
                    <span>$</span>

                    <input
                      value={command}
                      onChange={(event) =>
                        setCommand(event.target.value)
                      }
                      placeholder="SELECT 1"
                      aria-label={t("command")}
                      autoComplete="off"
                      maxLength={2000}
                      required
                    />
                  </div>

                  <button
                    type="submit"
                    className="button primary"
                    disabled={
                      busy ||
                      !chosenSession ||
                      !command.trim()
                    }
                  >
                    <Terminal size={18} />

                    {t("analyze")}
                  </button>
                </form>
              </div>

              <div className="panel">
                <h3>{t("commands")}</h3>

                <CommandTable
                  items={commands}
                  onInspect={setSelectedRisk}
                  locale={locale}
                />
              </div>
            </>
          )}

          {/* ==========================
              HIGH RISK ALERTS PAGE
          =========================== */}

          {page === "alerts" && (
            <div className="panel">
              <h3>
                <ShieldAlert size={22} />

                {t("highRisk")}
              </h3>

              <CommandTable
                items={alerts}
                onInspect={setSelectedRisk}
                locale={locale}
              />
            </div>
          )}

          {/* ==========================
              ADMIN AUDIT PAGE
          =========================== */}

          {page === "audit" && isAdmin && (
            <div className="panel">
              <h3>{t("audit")}</h3>

              {!audit.length ? (
                <EmptyState />
              ) : (
                <div className="table-wrapper">
                  <table>
                    <thead>
                      <tr>
                        <th>ID</th>
                        <th>{t("actor")}</th>
                        <th>{t("action")}</th>
                        <th>{t("session")}</th>
                        <th>{t("time")}</th>
                      </tr>
                    </thead>

                    <tbody>
                      {audit.map((item) => (
                        <tr key={item.id}>
                          <td>#{item.id}</td>

                          <td>
                            {item.actorId === 0
                              ? t("system")
                              : `#${item.actorId}`}
                          </td>

                          <td>
                            <span className="badge role-badge">
                              {item.action}
                            </span>
                          </td>

                          <td>
                            {item.sessionId
                              ? `#${item.sessionId}`
                              : "—"}
                          </td>

                          <td>
                            {formatDate(
                              item.createdAt,
                              locale
                            )}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </div>
          )}

          {/* ==========================
              MOCK LDAP IDENTITY PAGE
          =========================== */}

          {page === "identity" && (
            <div className="panel">
              <h3>
                <Fingerprint size={24} />

                {t("directory")}
              </h3>

              <div className="identity-avatar">
                {user.displayName?.charAt(0)}
              </div>

              <h2>{user.displayName}</h2>

              <div className="identity-fields">
                <div>
                  <small>{t("username")}</small>

                  <strong>{user.username}</strong>
                </div>

                <div>
                  <small>{t("role")}</small>

                  <strong>{user.role}</strong>
                </div>

                <div>
                  <small>User ID</small>

                  <strong>{user.id}</strong>
                </div>

                <div>
                  <small>Authentication</small>

                  <strong>HttpOnly Cookie</strong>
                </div>

                <div>
                  <small>Directory Provider</small>

                  <strong>
                    Mock Active Directory
                  </strong>
                </div>
              </div>

              <label>{t("dn")}</label>

              <div className="command-preview">
                <code>
                  {user.distinguishedName}
                </code>
              </div>
            </div>
          )}

          <footer className="main-footer">
            IrajeGuard PAM · {t("demo")}
          </footer>
        </section>
      </main>

      <RiskDetails
        item={selectedRisk}
        onClose={() => setSelectedRisk(null)}
      />
    </div>
  );
}