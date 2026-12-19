import { APIS_STATE_NAME, ApisState } from '../state/apis/apis.reducer';
import { AUTH_STATE_NAME, AuthState, authReducer } from '../state/auth/auth.reducer';
import { CLUSTERS_STATE_NAME, ClustersState } from '../state/clusters/clusters.reducer';
import { CONFIG_STATE_NAME, ConfigState, configReducer } from '../state/config/config.reducer';
import { IMPORT_STATE_NAME, ImportState } from '../state/import/import.reducer';
import { MOBILE_VIEW_STATE_NAME, MobileViewState, mobileViewReducer } from '../state/mobile-view/mobile-view.reducer';
import { SIDENAV_STATE_NAME, SidenavState, sidenavReducer } from '../state/sidenav/sidenav.reducer';
import { SUBSCRIPTIONS_STATE_NAME, SubscriptionsState } from '../state/subscriptions/subscriptions.reducer';

/**
 * Root state. Config is root because the policy catalog feeds several editors.
 * Feature slices register lazily with their module and stay optional here.
 */
export interface AppState {
  [AUTH_STATE_NAME]: AuthState;
  [SIDENAV_STATE_NAME]: SidenavState;
  [MOBILE_VIEW_STATE_NAME]: MobileViewState;
  [CONFIG_STATE_NAME]: ConfigState;
  [APIS_STATE_NAME]?: ApisState;
  [CLUSTERS_STATE_NAME]?: ClustersState;
  [SUBSCRIPTIONS_STATE_NAME]?: SubscriptionsState;
  [IMPORT_STATE_NAME]?: ImportState;
}

export const appReducer = {
  [AUTH_STATE_NAME]: authReducer,
  [SIDENAV_STATE_NAME]: sidenavReducer,
  [MOBILE_VIEW_STATE_NAME]: mobileViewReducer,
  [CONFIG_STATE_NAME]: configReducer,
};
