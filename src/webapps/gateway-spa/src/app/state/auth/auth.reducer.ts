import { createReducer, on } from '@ngrx/store';
import { AuthUser } from '../../core/model/auth.model';
import { clearAuthState, setAuthState } from './auth.action';

export const AUTH_STATE_NAME = 'auth';

export interface AuthState {
  isAuthenticated: boolean;
  /** True once the first OIDC check finished, whatever its result. */
  isInitialized: boolean;
  user: AuthUser | null;
}

export const initialAuthState: AuthState = {
  isAuthenticated: false,
  isInitialized: false,
  user: null,
};

export const authReducer = createReducer(
  initialAuthState,
  on(setAuthState, (_, { user }): AuthState => ({ isAuthenticated: true, isInitialized: true, user })),
  on(clearAuthState, (): AuthState => ({ isAuthenticated: false, isInitialized: true, user: null })),
);
