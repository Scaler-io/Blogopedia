import { createFeatureSelector, createSelector } from '@ngrx/store';
import { CONFIG_STATE_NAME, ConfigState } from './config.reducer';

const selectConfigState = createFeatureSelector<ConfigState>(CONFIG_STATE_NAME);

export const selectConfigStatus = createSelector(selectConfigState, state => state.status);
export const selectEffectiveConfig = createSelector(selectConfigState, state => state.effective);
export const selectPolicies = createSelector(selectConfigState, state => state.policies);
export const selectConfigLoading = createSelector(selectConfigState, state => state.isLoading);
export const selectConfigError = createSelector(selectConfigState, state => state.error);
