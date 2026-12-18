import { createReducer, on } from '@ngrx/store';
import { DashboardSummary } from '../../core/model/dashboard.model';
import { loadDashboard, loadDashboardFailure, loadDashboardSuccess } from './dashboard.action';

export const DASHBOARD_STATE_NAME = 'dashboard';

export interface DashboardState {
  summary: DashboardSummary | null;
  isLoading: boolean;
  error: string | null;
}

export const initialDashboardState: DashboardState = {
  summary: null,
  isLoading: false,
  error: null,
};

export const dashboardReducer = createReducer(
  initialDashboardState,
  on(loadDashboard, (state): DashboardState => ({ ...state, isLoading: true, error: null })),
  on(loadDashboardSuccess, (_, { summary }): DashboardState => ({ summary, isLoading: false, error: null })),
  on(loadDashboardFailure, (state, { error }): DashboardState => ({ ...state, isLoading: false, error })),
);
