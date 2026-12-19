import { createAction, props } from '@ngrx/store';
import { AuthUser } from '../../core/model/auth.model';

export const setAuthState = createAction(
  '[Auth] Set auth state',
  props<{ user: AuthUser }>(),
);

export const clearAuthState = createAction('[Auth] Clear auth state');
