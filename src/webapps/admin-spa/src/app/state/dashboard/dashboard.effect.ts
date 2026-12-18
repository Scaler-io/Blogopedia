import { Injectable, inject } from '@angular/core';
import { Actions, createEffect, ofType } from '@ngrx/effects';
import { catchError, map, of, switchMap } from 'rxjs';
import { DASHBOARD_SERVICE_TOKEN } from '../../core/services/interface/dashboard-service.interface';
import { loadDashboard, loadDashboardFailure, loadDashboardSuccess } from './dashboard.action';

@Injectable()
export class DashboardEffects {
  private readonly actions$ = inject(Actions);
  private readonly dashboardService = inject(DASHBOARD_SERVICE_TOKEN);

  readonly loadDashboard$ = createEffect(() =>
    this.actions$.pipe(
      ofType(loadDashboard),
      switchMap(() =>
        this.dashboardService.getDashboardSummary().pipe(
          map(summary => loadDashboardSuccess({ summary })),
          catchError(() => of(loadDashboardFailure({ error: 'Dashboard data could not be loaded.' }))),
        ),
      ),
    ),
  );
}
