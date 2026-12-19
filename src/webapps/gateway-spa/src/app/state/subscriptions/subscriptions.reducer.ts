import { createReducer, on } from '@ngrx/store';
import { ApiSummary } from '../../core/model/api.model';
import { PagedResponse } from '../../core/model/common.model';
import { Subscription, SubscriptionListQuery, SubscriptionSummary } from '../../core/model/subscription.model';
import {
  clearSubscriptionsError,
  createSubscription,
  createSubscriptionSuccess,
  deleteSubscription,
  deleteSubscriptionSuccess,
  loadApiOptionsSuccess,
  loadSubscription,
  loadSubscriptionSuccess,
  loadSubscriptions,
  loadSubscriptionsSuccess,
  regenerateKey,
  regenerateKeySuccess,
  setSubscriptionApis,
  setSubscriptionStatus,
  subscriptionChanged,
  subscriptionsFailure,
  updateSubscription,
} from './subscriptions.action';

export const SUBSCRIPTIONS_STATE_NAME = 'subscriptions';

export interface SubscriptionsState {
  query: SubscriptionListQuery;
  list: PagedResponse<SubscriptionSummary> | null;
  selected: Subscription | null;
  apiOptions: ApiSummary[];
  isLoading: boolean;
  isSaving: boolean;
  error: string | null;
}

export const initialSubscriptionsState: SubscriptionsState = {
  query: { page: 1, pageSize: 20, status: null, apiId: null, search: null },
  list: null,
  selected: null,
  apiOptions: [],
  isLoading: false,
  isSaving: false,
  error: null,
};

export const subscriptionsReducer = createReducer(
  initialSubscriptionsState,
  on(loadSubscriptions, (state, { query }): SubscriptionsState => ({ ...state, query, isLoading: true, error: null })),
  on(loadSubscriptionsSuccess, (state, { page }): SubscriptionsState => ({ ...state, list: page, isLoading: false })),
  on(loadSubscription, (state, { id }): SubscriptionsState => ({
    ...state,
    selected: state.selected?.id === id ? state.selected : null,
    isLoading: true,
    error: null,
  })),
  on(loadSubscriptionSuccess, (state, { subscription }): SubscriptionsState => ({
    ...state,
    selected: subscription,
    isLoading: false,
  })),
  on(loadApiOptionsSuccess, (state, { apis }): SubscriptionsState => ({ ...state, apiOptions: apis })),
  on(
    createSubscription,
    updateSubscription,
    setSubscriptionApis,
    setSubscriptionStatus,
    regenerateKey,
    deleteSubscription,
    (state): SubscriptionsState => ({ ...state, isSaving: true, error: null }),
  ),
  on(createSubscriptionSuccess, subscriptionChanged, (state, { subscription }): SubscriptionsState => ({
    ...state,
    selected: subscription,
    isSaving: false,
  })),
  on(regenerateKeySuccess, (state): SubscriptionsState => ({ ...state, isSaving: false })),
  on(deleteSubscriptionSuccess, (state): SubscriptionsState => ({ ...state, selected: null, isSaving: false })),
  on(subscriptionsFailure, (state, { error }): SubscriptionsState => ({ ...state, isLoading: false, isSaving: false, error })),
  on(clearSubscriptionsError, (state): SubscriptionsState => ({ ...state, error: null })),
);
