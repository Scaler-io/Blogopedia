import { createAction, props } from '@ngrx/store';
import { ApiDetail, ApiListQuery, ApiRequest, ApiSummary } from '../../core/model/api.model';
import { PagedResponse } from '../../core/model/common.model';
import { ReimportDiff, ReimportRequest } from '../../core/model/import.model';
import { RouteRequest, RouteResponse } from '../../core/model/route.model';
import { SubscriptionSummary } from '../../core/model/subscription.model';

export const loadApis = createAction('[Apis] Load list', props<{ query: ApiListQuery }>());
export const loadApisSuccess = createAction('[Apis] Load list success', props<{ page: PagedResponse<ApiSummary> }>());

export const loadApi = createAction('[Apis] Load detail', props<{ id: string }>());
export const loadApiSuccess = createAction('[Apis] Load detail success', props<{ api: ApiDetail }>());

export const loadApiSubscriptions = createAction('[Apis] Load subscriptions', props<{ id: string }>());
export const loadApiSubscriptionsSuccess = createAction(
  '[Apis] Load subscriptions success',
  props<{ subscriptions: SubscriptionSummary[] }>(),
);

export const createApi = createAction('[Apis] Create', props<{ request: ApiRequest }>());
export const createApiSuccess = createAction('[Apis] Create success', props<{ api: ApiDetail }>());

export const updateApi = createAction('[Apis] Update', props<{ id: string; request: ApiRequest }>());
export const publishApi = createAction('[Apis] Publish', props<{ id: string }>());
export const disableApi = createAction('[Apis] Disable', props<{ id: string }>());
/** Update, publish, and disable all return the fresh API. */
export const apiChanged = createAction('[Apis] Changed', props<{ api: ApiDetail; message: string }>());

export const deleteApi = createAction('[Apis] Delete', props<{ id: string }>());
export const deleteApiSuccess = createAction('[Apis] Delete success', props<{ id: string }>());

export const saveRoute = createAction(
  '[Apis] Save route',
  props<{ apiId: string; id: string | null; request: RouteRequest }>(),
);
export const saveRouteSuccess = createAction('[Apis] Save route success', props<{ route: RouteResponse }>());

export const deleteRoute = createAction('[Apis] Delete route', props<{ apiId: string; id: string }>());
export const deleteRouteSuccess = createAction('[Apis] Delete route success', props<{ apiId: string; id: string }>());

export const reimportApi = createAction('[Apis] Reimport', props<{ id: string; request: ReimportRequest }>());
export const reimportApiSuccess = createAction('[Apis] Reimport success', props<{ diff: ReimportDiff }>());
export const clearReimportDiff = createAction('[Apis] Clear reimport diff');

export const apisFailure = createAction('[Apis] Failure', props<{ error: string }>());
export const clearApisError = createAction('[Apis] Clear error');
