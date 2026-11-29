import { useState } from "react";
import { useDispatch } from "react-redux";
import { useTranslation } from "react-i18next";

import {
  ShieldCheck,
  UserRound,
  LockKeyhole,
  Eye,
  EyeOff,
  Fingerprint,
  Server,
  Activity,
} from "lucide-react";

import { api } from "../services/api";
import { setUser } from "../redux/store";

export default function Login({
  initialError = "",
}) {
  const dispatch = useDispatch();

  const { t, i18n } = useTranslation();

  const [username, setUsername] = useState("");

  const [password, setPassword] = useState("");

  const [showPassword, setShowPassword] =
    useState(false);

  const [error, setError] =
    useState(initialError);

  const [loading, setLoading] =
    useState(false);

  async function handleLogin(event) {
    event.preventDefault();

    setError("");
    setLoading(true);

    try {
      const response = await api.login(
        username.trim(),
        password
      );

      dispatch(setUser(response.user));

      setPassword("");
    } catch (err) {
      setError(
        err.status === 401
          ? "Invalid username or password."
          : err.message
      );
    } finally {
      setLoading(false);
    }
  }

  return (
    <div className="login-layout">
      <section className="login-banner">
        <div className="brand">
          <div className="brand-icon">
            <ShieldCheck size={30} />
          </div>

          <div>
            <h2>IrajeGuard PAM</h2>

            <small>
              PRIVILEGED ACCESS MANAGEMENT
            </small>
          </div>
        </div>

        <div className="banner-content">
          <span className="eyebrow">
            INTELLIGENT ACCESS SECURITY
          </span>

          <h1>
            Control access.
            <br />

            <span>Detect risk.</span>
            <br />

            Protect identities.
          </h1>

          <p>
            A unified platform for monitoring
            privileged access, analyzing command risk
            and protecting enterprise identities.
          </p>

          <div className="banner-feature">
            <Fingerprint size={26} />

            <div>
              <strong>Identity Security</strong>

              <small>
                Role-based access management
              </small>
            </div>
          </div>

          <div className="banner-feature">
            <Server size={26} />

            <div>
              <strong>Just-in-Time Access</strong>

              <small>
                Temporary privileged sessions
              </small>
            </div>
          </div>

          <div className="banner-feature">
            <Activity size={26} />

            <div>
              <strong>Explainable Risk Engine</strong>

              <small>
                Real-time security monitoring
              </small>
            </div>
          </div>
        </div>

        <small>
          Independent educational PAM prototype
        </small>
      </section>

      <section className="login-section">
        <div className="login-card">
          <div className="language-switch">
            {["en", "hi", "mr"].map((language) => (
              <button
                type="button"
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
            ))}
          </div>

          <div className="login-icon">
            <ShieldCheck size={40} />
          </div>

          <h1>{t("login")}</h1>

          <p className="muted">
            {t("loginSubtitle")}
          </p>

          {error && (
            <div
              className="message error-message"
              role="alert"
            >
              {error}
            </div>
          )}

          <form onSubmit={handleLogin}>
            <label htmlFor="username">
              {t("username")}
            </label>

            <div className="input-with-icon">
              <UserRound size={19} />

              <input
                id="username"
                value={username}
                onChange={(event) =>
                  setUsername(event.target.value)
                }
                placeholder="vinit / admin"
                autoComplete="username"
                required
              />
            </div>

            <label htmlFor="password">
              {t("password")}
            </label>

            <div className="input-with-icon">
              <LockKeyhole size={19} />

              <input
                id="password"
                type={
                  showPassword
                    ? "text"
                    : "password"
                }
                value={password}
                onChange={(event) =>
                  setPassword(event.target.value)
                }
                placeholder="Enter your password"
                autoComplete="current-password"
                required
              />

              <button
                type="button"
                className="icon-button"
                aria-label={
                  showPassword
                    ? "Hide password"
                    : "Show password"
                }
                onClick={() =>
                  setShowPassword(!showPassword)
                }
              >
                {showPassword ? (
                  <EyeOff size={18} />
                ) : (
                  <Eye size={18} />
                )}
              </button>
            </div>

            <button
              type="submit"
              className="button primary full-width"
              disabled={loading}
            >
              {loading
                ? t("loading")
                : t("login")}
            </button>
          </form>

          <div className="demo-accounts">
            <strong>Available Demo Accounts</strong>

            <div>
              <span>Developer</span>
              <code>vinit</code>
            </div>

            <div>
              <span>SuperAdmin</span>
              <code>admin</code>
            </div>

            <small>
              Use the passwords configured in
              your ASP.NET Core backend.
            </small>
          </div>

          <p className="login-security">
            <LockKeyhole size={14} />

            HttpOnly Cookie · RBAC · Mock LDAP
          </p>
        </div>
      </section>
    </div>
  );
}