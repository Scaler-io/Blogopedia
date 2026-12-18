import { createAction, props } from '@ngrx/store';
import { DashboardSummary } from '../../core/model/dashboard.model';

export const loadDashboard = createAction('[Dashboard] Load');

export const loadDashboardSuccess = createAction(
  '[Dashboard] Load success',
  props<{ summary: DashboardSummary }>(),
);

export const loadDashboardFailure = createAction(
  '[Dashboard] Load failure',
  props<{ error: string }>(),
);
