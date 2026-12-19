import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedResponse } from '../../model/common.model';
import {
  Subscription,
  SubscriptionCreated,
  SubscriptionKeySecret,
  SubscriptionKeySlot,
  SubscriptionListQuery,
  SubscriptionRequest,
  SubscriptionStatus,
  SubscriptionSummary,
} from '../../model/subscription.model';
import { ISubscriptionsService } from '../interface/subscriptions-service.interface';
import { GATEWAY_MANAGEMENT_URL, toHttpParams } from './gateway-api.constants';

const SUBSCRIPTIONS_URL = `${GATEWAY_MANAGEMENT_URL}/subscriptions`;

const STATUS_ACTIONS: Record<SubscriptionStatus, string> = {
  Active: 'activate',
  Suspended: 'suspend',
  Revoked: 'revoke',
};

@Injectable()
export class SubscriptionsApiService implements ISubscriptionsService {
  private readonly http = inject(HttpClient);

  list(query: SubscriptionListQuery): Observable<PagedResponse<SubscriptionSummary>> {
    const params = toHttpParams({
      page: query.page,
      pageSize: query.pageSize,
      status: query.status,
      apiId: query.apiId,
      search: query.search,
    });
    return this.http.get<PagedResponse<SubscriptionSummary>>(SUBSCRIPTIONS_URL, { params });
  }

  get(id: string): Observable<Subscription> {
    return this.http.get<Subscription>(`${SUBSCRIPTIONS_URL}/${id}`);
  }

  create(request: SubscriptionRequest): Observable<SubscriptionCreated> {
    return this.http.post<SubscriptionCreated>(SUBSCRIPTIONS_URL, request);
  }

  update(id: string, request: SubscriptionRequest): Observable<Subscription> {
    return this.http.put<Subscription>(`${SUBSCRIPTIONS_URL}/${id}`, request);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${SUBSCRIPTIONS_URL}/${id}`);
  }

  setApis(id: string, apiIds: string[]): Observable<Subscription> {
    return this.http.put<Subscription>(`${SUBSCRIPTIONS_URL}/${id}/apis`, { apiIds });
  }

  regenerateKey(id: string, slot: SubscriptionKeySlot): Observable<SubscriptionKeySecret> {
    return this.http.post<SubscriptionKeySecret>(`${SUBSCRIPTIONS_URL}/${id}/keys/${slot}/regenerate`, null);
  }

  setStatus(id: string, status: SubscriptionStatus): Observable<Subscription> {
    return this.http.post<Subscription>(`${SUBSCRIPTIONS_URL}/${id}/${STATUS_ACTIONS[status]}`, null);
  }
}
