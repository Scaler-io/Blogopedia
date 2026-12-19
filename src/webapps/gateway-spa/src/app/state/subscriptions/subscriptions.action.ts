import { createAction, props } from '@ngrx/store';
import { ApiSummary } from '../../core/model/api.model';
import { PagedResponse } from '../../core/model/common.model';
import {
  Subscription,
  SubscriptionKeySlot,
  SubscriptionListQuery,
  SubscriptionRequest,
  SubscriptionStatus,
  SubscriptionSummary,
} from '../../core/model/subscription.model';

export const loadSubscriptions = createAction('[Subscriptions] Load list', props<{ query: SubscriptionListQuery }>());
export const loadSubscriptionsSuccess = createAction(
  '[Subscriptions] Load list success',
  props<{ page: PagedResponse<SubscriptionSummary> }>(),
);

export const loadSubscription = createAction('[Subscriptions] Load detail', props<{ id: string }>());
export const loadSubscriptionSuccess = createAction(
  '[Subscriptions] Load detail success',
  props<{ subscription: Subscription }>(),
);

/** APIs offered in the assignment picker. */
export const loadApiOptions = createAction('[Subscriptions] Load API options');
export const loadApiOptionsSuccess = createAction('[Subscriptions] Load API options success', props<{ apis: ApiSummary[] }>());

/** Keys from the create and regenerate responses go to the show-once dialog, never into an action. */
export const createSubscription = createAction('[Subscriptions] Create', props<{ request: SubscriptionRequest }>());
export const createSubscriptionSuccess = createAction(
  '[Subscriptions] Create success',
  props<{ subscription: Subscription }>(),
);

export const updateSubscription = createAction(
  '[Subscriptions] Update',
  props<{ id: string; request: SubscriptionRequest }>(),
);
export const setSubscriptionApis = createAction('[Subscriptions] Set APIs', props<{ id: string; apiIds: string[] }>());
export const setSubscriptionStatus = createAction(
  '[Subscriptions] Set status',
  props<{ id: string; status: SubscriptionStatus }>(),
);
export const subscriptionChanged = createAction(
  '[Subscriptions] Changed',
  props<{ subscription: Subscription; message: string }>(),
);

export const regenerateKey = createAction('[Subscriptions] Regenerate key', props<{ id: string; slot: SubscriptionKeySlot }>());
export const regenerateKeySuccess = createAction(
  '[Subscriptions] Regenerate key success',
  props<{ id: string; slot: SubscriptionKeySlot }>(),
);

export const deleteSubscription = createAction('[Subscriptions] Delete', props<{ id: string }>());
export const deleteSubscriptionSuccess = createAction('[Subscriptions] Delete success', props<{ id: string }>());

export const subscriptionsFailure = createAction('[Subscriptions] Failure', props<{ error: string }>());
export const clearSubscriptionsError = createAction('[Subscriptions] Clear error');
