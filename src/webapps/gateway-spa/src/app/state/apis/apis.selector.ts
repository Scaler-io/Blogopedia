import { createFeatureSelector, createSelector } from '@ngrx/store';
import { APIS_STATE_NAME, ApisState } from './apis.reducer';

const selectApisState = createFeatureSelector<ApisState>(APIS_STATE_NAME);

export const selectApisQuery = createSelector(selectApisState, state => state.query);
export const selectApisPage = createSelector(selectApisState, state => state.list);
export const selectSelectedApi = createSelector(selectApisState, state => state.selected);
export const selectApiSubscriptions = createSelector(selectApisState, state => state.subscriptions);
export const selectReimportDiff = createSelector(selectApisState, state => state.reimportDiff);
export const selectApisLoading = createSelector(selectApisState, state => state.isLoading);
export const selectApisSaving = createSelector(selectApisState, state => state.isSaving);
export const selectApisError = createSelector(selectApisState, state => state.error);
