import { createReducer, on } from '@ngrx/store';
import { ClusterResponse, ClusterSummary } from '../../core/model/cluster.model';
import { PageQuery, PagedResponse } from '../../core/model/common.model';
import {
  clearClustersError,
  clearSelectedCluster,
  clustersFailure,
  deleteCluster,
  deleteClusterSuccess,
  loadCluster,
  loadClusterSuccess,
  loadClusters,
  loadClustersSuccess,
  saveCluster,
  saveClusterSuccess,
} from './clusters.action';

export const CLUSTERS_STATE_NAME = 'clusters';

export interface ClustersState {
  query: PageQuery;
  list: PagedResponse<ClusterSummary> | null;
  selected: ClusterResponse | null;
  isLoading: boolean;
  isSaving: boolean;
  error: string | null;
}

export const initialClustersState: ClustersState = {
  query: { page: 1, pageSize: 20 },
  list: null,
  selected: null,
  isLoading: false,
  isSaving: false,
  error: null,
};

export const clustersReducer = createReducer(
  initialClustersState,
  on(loadClusters, (state, { query }): ClustersState => ({ ...state, query, isLoading: true, error: null })),
  on(loadClustersSuccess, (state, { page }): ClustersState => ({ ...state, list: page, isLoading: false })),
  on(loadCluster, (state, { id }): ClustersState => ({
    ...state,
    selected: state.selected?.id === id ? state.selected : null,
    isLoading: true,
    error: null,
  })),
  on(loadClusterSuccess, (state, { cluster }): ClustersState => ({ ...state, selected: cluster, isLoading: false })),
  on(clearSelectedCluster, (state): ClustersState => ({ ...state, selected: null, error: null })),
  on(saveCluster, deleteCluster, (state): ClustersState => ({ ...state, isSaving: true, error: null })),
  on(saveClusterSuccess, (state, { cluster }): ClustersState => ({ ...state, selected: cluster, isSaving: false })),
  on(deleteClusterSuccess, (state): ClustersState => ({ ...state, selected: null, isSaving: false })),
  on(clustersFailure, (state, { error }): ClustersState => ({ ...state, isLoading: false, isSaving: false, error })),
  on(clearClustersError, (state): ClustersState => ({ ...state, error: null })),
);
