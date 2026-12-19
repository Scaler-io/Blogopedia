import { createAction, props } from '@ngrx/store';
import { ClusterRequest, ClusterResponse, ClusterSummary } from '../../core/model/cluster.model';
import { PageQuery, PagedResponse } from '../../core/model/common.model';

export const loadClusters = createAction('[Clusters] Load list', props<{ query: PageQuery }>());
export const loadClustersSuccess = createAction('[Clusters] Load list success', props<{ page: PagedResponse<ClusterSummary> }>());

export const loadCluster = createAction('[Clusters] Load detail', props<{ id: string }>());
export const loadClusterSuccess = createAction('[Clusters] Load detail success', props<{ cluster: ClusterResponse }>());
export const clearSelectedCluster = createAction('[Clusters] Clear selected');

export const saveCluster = createAction('[Clusters] Save', props<{ id: string | null; request: ClusterRequest }>());
export const saveClusterSuccess = createAction(
  '[Clusters] Save success',
  props<{ cluster: ClusterResponse; created: boolean }>(),
);

export const deleteCluster = createAction('[Clusters] Delete', props<{ id: string }>());
export const deleteClusterSuccess = createAction('[Clusters] Delete success', props<{ id: string }>());

export const clustersFailure = createAction('[Clusters] Failure', props<{ error: string }>());
export const clearClustersError = createAction('[Clusters] Clear error');
