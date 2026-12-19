import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ClusterRequest, ClusterResponse, ClusterSummary } from '../../model/cluster.model';
import { PageQuery, PagedResponse } from '../../model/common.model';
import { IClustersService } from '../interface/clusters-service.interface';
import { GATEWAY_MANAGEMENT_URL, toHttpParams } from './gateway-api.constants';

const CLUSTERS_URL = `${GATEWAY_MANAGEMENT_URL}/clusters`;

@Injectable()
export class ClustersApiService implements IClustersService {
  private readonly http = inject(HttpClient);

  list(query: PageQuery): Observable<PagedResponse<ClusterSummary>> {
    const params = toHttpParams({ page: query.page, pageSize: query.pageSize, search: query.search });
    return this.http.get<PagedResponse<ClusterSummary>>(CLUSTERS_URL, { params });
  }

  get(id: string): Observable<ClusterResponse> {
    return this.http.get<ClusterResponse>(`${CLUSTERS_URL}/${id}`);
  }

  create(request: ClusterRequest): Observable<ClusterResponse> {
    return this.http.post<ClusterResponse>(CLUSTERS_URL, request);
  }

  update(id: string, request: ClusterRequest): Observable<ClusterResponse> {
    return this.http.put<ClusterResponse>(`${CLUSTERS_URL}/${id}`, request);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${CLUSTERS_URL}/${id}`);
  }
}
