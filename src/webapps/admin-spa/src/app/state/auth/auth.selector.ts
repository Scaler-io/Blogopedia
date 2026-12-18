import { MemoizedSelector, createFeatureSelector, createSelector } from '@ngrx/store';
import { hasPermission } from '../../core/auth/permissions';
import { AUTH_STATE_NAME, AuthState } from './auth.reducer';

const selectAuthState = createFeatureSelector<AuthState>(AUTH_STATE_NAME);

export const selectAuthUser = createSelector(selectAuthState, state => state.user);
export const selectIsAuthenticated = createSelector(selectAuthState, state => state.isAuthenticated);
export const selectIsAuthInitialized = createSelector(selectAuthState, state => state.isInitialized);
export const selectAuthPermissions = createSelector(selectAuthUser, user => user?.permissions ?? []);

const permissionSelectors = new Map<string, MemoizedSelector<object, boolean>>();

/** Memoized per permission so `store.selectSignal(selectHasPermission('x'))` stays stable. */
export function selectHasPermission(permission: string): MemoizedSelector<object, boolean> {
  let selector = permissionSelectors.get(permission);
  if (!selector) {
    selector = createSelector(selectAuthPermissions, permissions => hasPermission(permissions, permission));
    permissionSelectors.set(permission, selector);
  }
  return selector;
}
