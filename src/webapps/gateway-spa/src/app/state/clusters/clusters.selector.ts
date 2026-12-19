import { createFeatureSelector, createSelector } from '@ngrx/store';
import { CLUSTERS_STATE_NAME, ClustersState } from './clusters.reducer';

const selectClustersState = createFeatureSelector<ClustersState>(CLUSTERS_STATE_NAME);

export const selectClustersQuery = createSelector(selectClustersState, state => state.query);
export const selectClustersPage = createSelector(selectClustersState, state => state.list);
export const selectSelectedCluster = createSelector(selectClustersState, state => state.selected);
export const selectClustersLoading = createSelector(selectClustersState, state => state.isLoading);
export const selectClustersSaving = createSelector(selectClustersState, state => state.isSaving);
export const selectClustersError = createSelector(selectClustersState, state => state.error);
