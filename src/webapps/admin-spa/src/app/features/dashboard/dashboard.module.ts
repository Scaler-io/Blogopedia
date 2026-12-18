import { NgModule } from '@angular/core';
import { EffectsModule } from '@ngrx/effects';
import { StoreModule } from '@ngrx/store';
import { DASHBOARD_SERVICE_TOKEN } from '../../core/services/interface/dashboard-service.interface';
import { DashboardMockService } from '../../core/services/mock/dashboard-mock.service';
import { SharedModule } from '../../shared/shared.module';
import { DashboardEffects } from '../../state/dashboard/dashboard.effect';
import { DASHBOARD_STATE_NAME, dashboardReducer } from '../../state/dashboard/dashboard.reducer';
import { DashboardRoutingModule } from './dashboard-routing.module';
import { DashboardComponent } from './dashboard.component';

@NgModule({
  declarations: [DashboardComponent],
  imports: [
    SharedModule,
    DashboardRoutingModule,
    StoreModule.forFeature(DASHBOARD_STATE_NAME, dashboardReducer),
    EffectsModule.forFeature([DashboardEffects]),
  ],
  // Swap the mock for a Gateway-backed service here once the dashboard API exists.
  providers: [{ provide: DASHBOARD_SERVICE_TOKEN, useClass: DashboardMockService }],
})
export class DashboardModule {}
