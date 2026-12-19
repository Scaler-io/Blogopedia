import { InjectionToken } from '@angular/core';
import { Observable } from 'rxjs';
import { ClusterRequest, ClusterResponse, ClusterSummary } from '../../model/cluster.model';
import { PageQuery, PagedResponse } from '../../model/common.model';

export interface IClustersService {
  list(query: PageQuery): Observable<PagedResponse<ClusterSummary>>;
  get(id: string): Observable<ClusterResponse>;
  create(request: ClusterRequest): Observable<ClusterResponse>;
  update(id: string, request: ClusterRequest): Observable<ClusterResponse>;
  delete(id: string): Observable<void>;
}

export const CLUSTERS_SERVICE_TOKEN = new InjectionToken<IClustersService>('ClustersService');
