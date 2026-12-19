import { createReducer, on } from '@ngrx/store';
import { ConfigStatus, EffectiveConfig, PolicyCatalog } from '../../core/model/config.model';
import {
  loadConfigStatus,
  loadConfigStatusFailure,
  loadConfigStatusSuccess,
  loadEffectiveConfig,
  loadEffectiveConfigFailure,
  loadEffectiveConfigSuccess,
  loadPoliciesFailure,
  loadPoliciesSuccess,
} from './config.action';

export const CONFIG_STATE_NAME = 'config';

export interface ConfigState {
  status: ConfigStatus | null;
  effective: EffectiveConfig | null;
  policies: PolicyCatalog | null;
  isLoading: boolean;
  error: string | null;
}

export const initialConfigState: ConfigState = {
  status: null,
  effective: null,
  policies: null,
  isLoading: false,
  error: null,
};

export const configReducer = createReducer(
  initialConfigState,
  on(loadConfigStatus, loadEffectiveConfig, (state): ConfigState => ({ ...state, isLoading: true, error: null })),
  on(loadConfigStatusSuccess, (state, { status }): ConfigState => ({ ...state, status, isLoading: false })),
  on(loadEffectiveConfigSuccess, (state, { effective }): ConfigState => ({ ...state, effective, isLoading: false })),
  on(loadPoliciesSuccess, (state, { policies }): ConfigState => ({ ...state, policies })),
  on(
    loadConfigStatusFailure,
    loadEffectiveConfigFailure,
    loadPoliciesFailure,
    (state, { error }): ConfigState => ({ ...state, isLoading: false, error }),
  ),
);
