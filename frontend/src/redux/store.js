import {
  configureStore,
  createSlice,
} from "@reduxjs/toolkit";

const initialState = {
  user: null,
  sessions: [],
  commands: [],
  alerts: [],
  audit: [],
  targets: [],
  connectionStatus: "Disconnected",
};

const pamSlice = createSlice({
  name: "pam",

  initialState,

  reducers: {
    setUser(state, action) {
      return {
        ...initialState,
        user: action.payload,
      };
    },

    setDashboardData(state, action) {
      state.sessions = action.payload.sessions;
      state.commands = action.payload.commands;
      state.audit = action.payload.audit;
      state.targets = action.payload.targets;

      state.alerts = state.commands.filter(
        (command) => command.risk >= 70
      );
    },

    setConnectionStatus(state, action) {
      state.connectionStatus = action.payload;
    },

    clearSession() {
      return initialState;
    },
  },
});

export const {
  setUser,
  setDashboardData,
  setConnectionStatus,
  clearSession,
} = pamSlice.actions;

export const store = configureStore({
  reducer: {
    pam: pamSlice.reducer,
  },
});