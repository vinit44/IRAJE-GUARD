import {
  useEffect,
  useState,
} from "react";

import {
  useDispatch,
  useSelector,
} from "react-redux";

import { ShieldCheck } from "lucide-react";

import Login from "./pages/Login";
import Dashboard from "./pages/Dashboard";

import { api } from "./services/api";

import {
  setUser,
  clearSession,
} from "./redux/store";

export default function App() {
  const dispatch = useDispatch();

  const user = useSelector(
    (state) => state.pam.user
  );

  const [checking, setChecking] =
    useState(true);

  const [startupError, setStartupError] =
    useState("");

  useEffect(() => {
    let cancelled = false;

    async function restoreAuthentication() {
      try {
        const currentUser = await api.me();

        if (!cancelled) {
          dispatch(setUser(currentUser));
        }
      } catch (error) {
        if (cancelled) return;

        dispatch(clearSession());

        if (error.status !== 401) {
          setStartupError(
            "Backend unavailable. Make sure ASP.NET Core is running on port 5080."
          );
        }
      } finally {
        if (!cancelled) {
          setChecking(false);
        }
      }
    }

    restoreAuthentication();

    return () => {
      cancelled = true;
    };
  }, [dispatch]);

  if (checking) {
    return (
      <div className="loading-screen">
        <ShieldCheck size={58} />

        <h2>IrajeGuard PAM</h2>

        <div className="spinner" />

        <p>Checking secure session...</p>
      </div>
    );
  }

  if (!user) {
    return (
      <Login initialError={startupError} />
    );
  }

  return (
    <Dashboard
      key={`${user.id}-${user.role}`}
    />
  );
}