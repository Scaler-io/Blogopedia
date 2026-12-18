import { InjectionToken } from '@angular/core';
import { Observable } from 'rxjs';
import { DashboardSummary } from '../../model/dashboard.model';

export interface IDashboardService {
  getDashboardSummary(): Observable<DashboardSummary>;
}

export const DASHBOARD_SERVICE_TOKEN = new InjectionToken<IDashboardService>('DashboardService');
