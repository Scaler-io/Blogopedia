import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiDetail, ApiListQuery, ApiRequest, ApiSummary } from '../../model/api.model';
import { PagedResponse } from '../../model/common.model';
import { ReimportDiff, ReimportRequest } from '../../model/import.model';
import { RouteRequest, RouteResponse } from '../../model/route.model';
import { SubscriptionSummary } from '../../model/subscription.model';
import { IApisService } from '../interface/apis-service.interface';
import { GATEWAY_MANAGEMENT_URL, toHttpParams } from './gateway-api.constants';

const APIS_URL = `${GATEWAY_MANAGEMENT_URL}/apis`;

@Injectable()
export class ApisApiService implements IApisService {
  private readonly http = inject(HttpClient);

  list(query: ApiListQuery): Observable<PagedResponse<ApiSummary>> {
    const params = toHttpParams({ page: query.page, pageSize: query.pageSize, status: query.status, search: query.search });
    return this.http.get<PagedResponse<ApiSummary>>(APIS_URL, { params });
  }

  get(id: string): Observable<ApiDetail> {
    return this.http.get<ApiDetail>(`${APIS_URL}/${id}`);
  }

  listSubscriptions(id: string): Observable<SubscriptionSummary[]> {
    return this.http.get<SubscriptionSummary[]>(`${APIS_URL}/${id}/subscriptions`);
  }

  create(request: ApiRequest): Observable<ApiDetail> {
    return this.http.post<ApiDetail>(APIS_URL, request);
  }

  update(id: string, request: ApiRequest): Observable<ApiDetail> {
    return this.http.put<ApiDetail>(`${APIS_URL}/${id}`, request);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${APIS_URL}/${id}`);
  }

  publish(id: string): Observable<ApiDetail> {
    return this.http.post<ApiDetail>(`${APIS_URL}/${id}/publish`, null);
  }

  disable(id: string): Observable<ApiDetail> {
    return this.http.post<ApiDetail>(`${APIS_URL}/${id}/disable`, null);
  }

  reimport(id: string, request: ReimportRequest): Observable<ReimportDiff> {
    return this.http.post<ReimportDiff>(`${APIS_URL}/${id}/reimport`, request);
  }

  createRoute(apiId: string, request: RouteRequest): Observable<RouteResponse> {
    return this.http.post<RouteResponse>(`${APIS_URL}/${apiId}/routes`, request);
  }

  updateRoute(apiId: string, id: string, request: RouteRequest): Observable<RouteResponse> {
    return this.http.put<RouteResponse>(`${APIS_URL}/${apiId}/routes/${id}`, request);
  }

  deleteRoute(apiId: string, id: string): Observable<void> {
    return this.http.delete<void>(`${APIS_URL}/${apiId}/routes/${id}`);
  }
}
