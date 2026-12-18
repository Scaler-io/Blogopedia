import { AUTH_STATE_NAME, AuthState, authReducer } from '../state/auth/auth.reducer';
import { MOBILE_VIEW_STATE_NAME, MobileViewState, mobileViewReducer } from '../state/mobile-view/mobile-view.reducer';
import { SIDENAV_STATE_NAME, SidenavState, sidenavReducer } from '../state/sidenav/sidenav.reducer';
import { DASHBOARD_STATE_NAME, DashboardState } from '../state/dashboard/dashboard.reducer';

/** Root state. Feature slices (dashboard) register lazily with their module and stay optional here. */
export interface AppState {
  [AUTH_STATE_NAME]: AuthState;
  [SIDENAV_STATE_NAME]: SidenavState;
  [MOBILE_VIEW_STATE_NAME]: MobileViewState;
  [DASHBOARD_STATE_NAME]?: DashboardState;
}

export const appReducer = {
  [AUTH_STATE_NAME]: authReducer,
  [SIDENAV_STATE_NAME]: sidenavReducer,
  [MOBILE_VIEW_STATE_NAME]: mobileViewReducer,
};
