export class ApiError extends Error {
  constructor(message, status) {
    super(message);
    this.name = "ApiError";
    this.status = status;
  }
}

async function request(path, options = {}) {
  const response = await fetch(`/api${path}`, {
    ...options,
    credentials: "include",

    headers: {
      "Content-Type": "application/json",
      "X-PAM-Request": "1",
      ...options.headers,
    },
  });

  const text = await response.text();

  let data = null;

  if (text) {
    try {
      data = JSON.parse(text);
    } catch {
      data = null;
    }
  }

  if (!response.ok) {
    const errors = {
      400: "Invalid request.",
      401: "Unauthorized or invalid credentials.",
      403: "Forbidden: insufficient permissions.",
      404: "Resource not found.",
      409: "Session is expired or terminated.",
      500: "Backend server error.",
    };

    throw new ApiError(
      data?.message ||
        errors[response.status] ||
        "Request failed.",
      response.status
    );
  }

  return data;
}

export const api = {
  login: (username, password) =>
    request("/login", {
      method: "POST",
      body: JSON.stringify({
        username,
        password,
      }),
    }),

  logout: () =>
    request("/logout", {
      method: "POST",
    }),

  me: () => request("/me"),

  health: () => request("/health"),

  getTargets: () => request("/targets"),

  getSessions: () => request("/sessions"),

  getSession: (id) =>
    request(`/sessions/${id}`),

  startSession: (target, reason) =>
    request("/sessions", {
      method: "POST",
      body: JSON.stringify({
        target,
        reason,
      }),
    }),

  terminateSession: (id) =>
    request(`/sessions/${id}/terminate`, {
      method: "POST",
    }),

  getCommands: () => request("/commands"),

  getSessionCommands: (id) =>
    request(`/sessions/${id}/commands`),

  analyzeCommand: (id, command) =>
    request(`/sessions/${id}/commands`, {
      method: "POST",
      body: JSON.stringify({ command }),
    }),

  getAudit: () => request("/audit"),

  checkAdmin: () => request("/admin/check"),
};

export function parseUtc(value) {
  if (!value) return null;

  const input = String(value).replace(" ", "T");

  const normalized =
    /(?:Z|[+-]\d{2}:\d{2})$/i.test(input)
      ? input
      : `${input}Z`;

  const date = new Date(normalized);

  return Number.isNaN(date.getTime())
    ? null
    : date;
}

export function formatDate(value, locale = "en-IN") {
  const date = parseUtc(value);

  if (!date) return "—";

  return date.toLocaleString(locale, {
    timeZone: "Asia/Kolkata",
    dateStyle: "medium",
    timeStyle: "short",
  });
}