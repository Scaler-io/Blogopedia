import { createFeatureSelector, createSelector } from '@ngrx/store';
import { SUBSCRIPTIONS_STATE_NAME, SubscriptionsState } from './subscriptions.reducer';

const selectSubscriptionsState = createFeatureSelector<SubscriptionsState>(SUBSCRIPTIONS_STATE_NAME);

export const selectSubscriptionsQuery = createSelector(selectSubscriptionsState, state => state.query);
export const selectSubscriptionsPage = createSelector(selectSubscriptionsState, state => state.list);
export const selectSelectedSubscription = createSelector(selectSubscriptionsState, state => state.selected);
export const selectApiOptions = createSelector(selectSubscriptionsState, state => state.apiOptions);
export const selectSubscriptionsLoading = createSelector(selectSubscriptionsState, state => state.isLoading);
export const selectSubscriptionsSaving = createSelector(selectSubscriptionsState, state => state.isSaving);
export const selectSubscriptionsError = createSelector(selectSubscriptionsState, state => state.error);
