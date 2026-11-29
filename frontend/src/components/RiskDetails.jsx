import {
  ShieldAlert,
  X,
} from "lucide-react";

import { useTranslation } from "react-i18next";

export function riskLevel(score) {
  if (score >= 70) return "High";

  if (score >= 40) return "Medium";

  return "Low";
}

export function RiskBadge({ score }) {
  const { t } = useTranslation();

  const level = riskLevel(score);

  return (
    <span
      className={`badge risk-${level.toLowerCase()}`}
    >
      {score}/100 · {t(level)}
    </span>
  );
}

export default function RiskDetails({
  item,
  onClose,
}) {
  const { t } = useTranslation();

  if (!item) return null;

  const score = Number(item.risk || 0);

  const level = riskLevel(score);

  const color =
    score >= 70
      ? "#f87171"
      : score >= 40
        ? "#fbbf24"
        : "#34d399";

  const contributions = String(
    item.explanation || ""
  )
    .split(";")
    .map((part) => {
      const match = part
        .trim()
        .match(/^\+(\d+):\s*(.+)$/);

      return match
        ? {
            weight: Number(match[1]),
            reason: match[2],
          }
        : null;
    })
    .filter(Boolean);

  return (
    <div
      className="modal-overlay"
      onClick={onClose}
    >
      <section
        className="risk-modal panel"
        role="dialog"
        aria-modal="true"
        aria-label={t("explanation")}
        onClick={(event) => event.stopPropagation()}
      >
        <div className="panel-heading">
          <h3>
            <ShieldAlert size={22} />
            {t("explanation")}
          </h3>

          <button
            className="icon-button"
            onClick={onClose}
            aria-label={t("close")}
          >
            <X size={22} />
          </button>
        </div>

        <div className="risk-summary">
          <div
            className="risk-ring"
            style={{
              background: `conic-gradient(
                ${color} ${score}%,
                #263449 ${score}% 100%
              )`,
            }}
          >
            <div className="risk-ring-inner">
              <strong style={{ color }}>
                {score}
              </strong>

              <small>/ 100</small>
            </div>
          </div>

          <div>
            <h2 style={{ color }}>
              {t(level)}
            </h2>

            <p>{t("risk")}</p>

            <small>
              Session #{item.sessionId}
            </small>
          </div>
        </div>

        <div className="command-preview">
          <code>$ {item.command}</code>
        </div>

        {contributions.map((feature, index) => (
          <div
            className="contribution"
            key={index}
          >
            <div className="contribution-label">
              <span>{feature.reason}</span>

              <strong style={{ color }}>
                +{feature.weight}
              </strong>
            </div>

            <div className="progress-track">
              <div
                style={{
                  width: `${Math.min(
                    feature.weight,
                    100
                  )}%`,
                  background: color,
                }}
              />
            </div>
          </div>
        ))}

        <p className="explanation-text">
          {item.explanation}
        </p>

        <small>{t("simulation")}</small>
      </section>
    </div>
  );
}