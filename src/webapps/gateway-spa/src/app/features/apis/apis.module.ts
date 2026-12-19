import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { EffectsModule } from '@ngrx/effects';
import { StoreModule } from '@ngrx/store';
import { AdminRouteData } from '../../core/guards/permission-route-data';
import { ApisApiService } from '../../core/services/api/apis-api.service';
import { APIS_SERVICE_TOKEN } from '../../core/services/interface/apis-service.interface';
import { SharedModule } from '../../shared/shared.module';
import { ApisEffects } from '../../state/apis/apis.effect';
import { APIS_STATE_NAME, apisReducer } from '../../state/apis/apis.reducer';
import { ApiDetailComponent } from './api-detail/api-detail.component';
import { ApiFormDialogComponent } from './api-form-dialog/api-form-dialog.component';
import { ApiListComponent } from './api-list/api-list.component';
import { LiveConfigComponent } from './live-config/live-config.component';
import { RouteEditorComponent } from './route-editor/route-editor.component';

const routes: Routes = [
  {
    path: '',
    component: ApiListComponent,
    data: {
      title: 'Onboarded APIs',
      description: 'APIs, their routes, and whether they serve traffic through Gateway.',
      icon: 'apis',
    } satisfies AdminRouteData,
  },
  {
    path: 'live',
    component: LiveConfigComponent,
    data: {
      title: 'Live config',
      description: 'The exact YARP routes and clusters this Gateway instance is serving now.',
      icon: 'live',
    } satisfies AdminRouteData,
  },
  { path: ':id', component: ApiDetailComponent },
];

@NgModule({
  declarations: [ApiListComponent, ApiDetailComponent, ApiFormDialogComponent, RouteEditorComponent, LiveConfigComponent],
  imports: [
    SharedModule,
    RouterModule.forChild(routes),
    StoreModule.forFeature(APIS_STATE_NAME, apisReducer),
    EffectsModule.forFeature([ApisEffects]),
  ],
  providers: [{ provide: APIS_SERVICE_TOKEN, useClass: ApisApiService }],
})
export class ApisModule {}
