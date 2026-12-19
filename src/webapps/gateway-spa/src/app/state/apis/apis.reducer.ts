import { createReducer, on } from '@ngrx/store';
import { ApiDetail, ApiListQuery, ApiSummary } from '../../core/model/api.model';
import { PagedResponse } from '../../core/model/common.model';
import { ReimportDiff } from '../../core/model/import.model';
import { SubscriptionSummary } from '../../core/model/subscription.model';
import {
  apiChanged,
  apisFailure,
  clearApisError,
  clearReimportDiff,
  createApi,
  createApiSuccess,
  deleteApi,
  deleteApiSuccess,
  deleteRoute,
  deleteRouteSuccess,
  disableApi,
  loadApi,
  loadApiSubscriptionsSuccess,
  loadApiSuccess,
  loadApis,
  loadApisSuccess,
  publishApi,
  reimportApi,
  reimportApiSuccess,
  saveRoute,
  saveRouteSuccess,
  updateApi,
} from './apis.action';

export const APIS_STATE_NAME = 'apis';

export interface ApisState {
  query: ApiListQuery;
  list: PagedResponse<ApiSummary> | null;
  selected: ApiDetail | null;
  subscriptions: SubscriptionSummary[];
  reimportDiff: ReimportDiff | null;
  isLoading: boolean;
  isSaving: boolean;
  error: string | null;
}

export const initialApisState: ApisState = {
  query: { page: 1, pageSize: 20, status: null, search: null },
  list: null,
  selected: null,
  subscriptions: [],
  reimportDiff: null,
  isLoading: false,
  isSaving: false,
  error: null,
};

export const apisReducer = createReducer(
  initialApisState,
  on(loadApis, (state, { query }): ApisState => ({ ...state, query, isLoading: true, error: null })),
  on(loadApisSuccess, (state, { page }): ApisState => ({ ...state, list: page, isLoading: false })),
  on(loadApi, (state, { id }): ApisState => ({
    ...state,
    selected: state.selected?.id === id ? state.selected : null,
    subscriptions: state.selected?.id === id ? state.subscriptions : [],
    reimportDiff: state.selected?.id === id ? state.reimportDiff : null,
    isLoading: true,
    error: null,
  })),
  on(loadApiSuccess, (state, { api }): ApisState => ({ ...state, selected: api, isLoading: false })),
  on(loadApiSubscriptionsSuccess, (state, { subscriptions }): ApisState => ({ ...state, subscriptions })),
  on(
    createApi,
    updateApi,
    publishApi,
    disableApi,
    deleteApi,
    saveRoute,
    deleteRoute,
    reimportApi,
    (state): ApisState => ({ ...state, isSaving: true, error: null }),
  ),
  on(createApiSuccess, apiChanged, (state, { api }): ApisState => ({ ...state, selected: api, isSaving: false })),
  on(deleteApiSuccess, (state): ApisState => ({ ...state, selected: null, isSaving: false })),
  on(saveRouteSuccess, deleteRouteSuccess, (state): ApisState => ({ ...state, isSaving: false })),
  on(reimportApiSuccess, (state, { diff }): ApisState => ({ ...state, reimportDiff: diff, isSaving: false })),
  on(clearReimportDiff, (state): ApisState => ({ ...state, reimportDiff: null })),
  on(apisFailure, (state, { error }): ApisState => ({ ...state, isLoading: false, isSaving: false, error })),
  on(clearApisError, (state): ApisState => ({ ...state, error: null })),
);
