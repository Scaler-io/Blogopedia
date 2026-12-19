import { createSelector, createSlice, type PayloadAction } from '@reduxjs/toolkit';

export interface SessionUserSummary {
  sub: string;
  name: string;
  email: string;
  roles: string[];
}

export interface SessionState {
  isAuthenticated: boolean;
  user: SessionUserSummary | null;
  permissions: string[];
}

export const initialSessionState: SessionState = {
  isAuthenticated: false,
  user: null,
  permissions: [],
};

export const sessionSlice = createSlice({
  name: 'session',
  initialState: initialSessionState,
  reducers: {
    setSession(state, action: PayloadAction<SessionState>) {
      state.isAuthenticated = action.payload.isAuthenticated;
      state.user = action.payload.user;
      state.permissions = action.payload.permissions;
    },
    clearSession(state) {
      state.isAuthenticated = false;
      state.user = null;
      state.permissions = [];
    },
  },
});

export const { setSession, clearSession } = sessionSlice.actions;

const selectSessionBranch = (state: { session: SessionState }) => state.session;

export const selectIsAuthenticated = createSelector(
  [selectSessionBranch],
  (session) => session.isAuthenticated,
);

export const selectCurrentUser = createSelector([selectSessionBranch], (session) => session.user);

export const selectPermissions = createSelector(
  [selectSessionBranch],
  (session) => session.permissions,
);

export const selectHasPermission = createSelector(
  [selectPermissions, (_state: { session: SessionState }, permission: string) => permission],
  (permissions, permission) => permissions.includes(permission),
);
