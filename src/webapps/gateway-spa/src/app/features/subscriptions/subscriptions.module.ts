import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { EffectsModule } from '@ngrx/effects';
import { StoreModule } from '@ngrx/store';
import { AdminRouteData } from '../../core/guards/permission-route-data';
import { ApisApiService } from '../../core/services/api/apis-api.service';
import { SubscriptionsApiService } from '../../core/services/api/subscriptions-api.service';
import { APIS_SERVICE_TOKEN } from '../../core/services/interface/apis-service.interface';
import { SUBSCRIPTIONS_SERVICE_TOKEN } from '../../core/services/interface/subscriptions-service.interface';
import { SharedModule } from '../../shared/shared.module';
import { SubscriptionsEffects } from '../../state/subscriptions/subscriptions.effect';
import { SUBSCRIPTIONS_STATE_NAME, subscriptionsReducer } from '../../state/subscriptions/subscriptions.reducer';
import { SubscriptionDetailComponent } from './subscription-detail/subscription-detail.component';
import { SubscriptionFormDialogComponent } from './subscription-form-dialog/subscription-form-dialog.component';
import { SubscriptionListComponent } from './subscription-list/subscription-list.component';

const routes: Routes = [
  {
    path: '',
    component: SubscriptionListComponent,
    data: {
      title: 'Subscriptions',
      description: 'Issue keys to API callers and choose which onboarded APIs each key opens.',
      icon: 'key',
    } satisfies AdminRouteData,
  },
  { path: ':id', component: SubscriptionDetailComponent },
];

@NgModule({
  declarations: [SubscriptionListComponent, SubscriptionDetailComponent, SubscriptionFormDialogComponent],
  imports: [
    SharedModule,
    RouterModule.forChild(routes),
    StoreModule.forFeature(SUBSCRIPTIONS_STATE_NAME, subscriptionsReducer),
    EffectsModule.forFeature([SubscriptionsEffects]),
  ],
  providers: [
    { provide: SUBSCRIPTIONS_SERVICE_TOKEN, useClass: SubscriptionsApiService },
    { provide: APIS_SERVICE_TOKEN, useClass: ApisApiService },
  ],
})
export class SubscriptionsModule {}
