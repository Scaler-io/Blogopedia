import { InjectionToken } from '@angular/core';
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

export interface ISubscriptionsService {
  list(query: SubscriptionListQuery): Observable<PagedResponse<SubscriptionSummary>>;
  get(id: string): Observable<Subscription>;
  create(request: SubscriptionRequest): Observable<SubscriptionCreated>;
  update(id: string, request: SubscriptionRequest): Observable<Subscription>;
  delete(id: string): Observable<void>;
  setApis(id: string, apiIds: string[]): Observable<Subscription>;
  regenerateKey(id: string, slot: SubscriptionKeySlot): Observable<SubscriptionKeySecret>;
  setStatus(id: string, status: SubscriptionStatus): Observable<Subscription>;
}

export const SUBSCRIPTIONS_SERVICE_TOKEN = new InjectionToken<ISubscriptionsService>('SubscriptionsService');
