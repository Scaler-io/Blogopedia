import { InjectionToken } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiDetail, ApiListQuery, ApiRequest, ApiSummary } from '../../model/api.model';
import { PagedResponse } from '../../model/common.model';
import { ReimportDiff, ReimportRequest } from '../../model/import.model';
import { RouteRequest, RouteResponse } from '../../model/route.model';
import { SubscriptionSummary } from '../../model/subscription.model';

export interface IApisService {
  list(query: ApiListQuery): Observable<PagedResponse<ApiSummary>>;
  get(id: string): Observable<ApiDetail>;
  listSubscriptions(id: string): Observable<SubscriptionSummary[]>;
  create(request: ApiRequest): Observable<ApiDetail>;
  update(id: string, request: ApiRequest): Observable<ApiDetail>;
  delete(id: string): Observable<void>;
  publish(id: string): Observable<ApiDetail>;
  disable(id: string): Observable<ApiDetail>;
  reimport(id: string, request: ReimportRequest): Observable<ReimportDiff>;
  createRoute(apiId: string, request: RouteRequest): Observable<RouteResponse>;
  updateRoute(apiId: string, id: string, request: RouteRequest): Observable<RouteResponse>;
  deleteRoute(apiId: string, id: string): Observable<void>;
}

export const APIS_SERVICE_TOKEN = new InjectionToken<IApisService>('ApisService');
