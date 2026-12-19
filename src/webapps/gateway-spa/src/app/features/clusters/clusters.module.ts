import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { EffectsModule } from '@ngrx/effects';
import { StoreModule } from '@ngrx/store';
import { GatewayPermission } from '../../core/auth/permissions.constants';
import { AdminRouteData } from '../../core/guards/permission-route-data';
import { permissionGuard } from '../../core/guards/permission.guard';
import { ClustersApiService } from '../../core/services/api/clusters-api.service';
import { CLUSTERS_SERVICE_TOKEN } from '../../core/services/interface/clusters-service.interface';
import { SharedModule } from '../../shared/shared.module';
import { ClustersEffects } from '../../state/clusters/clusters.effect';
import { CLUSTERS_STATE_NAME, clustersReducer } from '../../state/clusters/clusters.reducer';
import { ClusterEditorComponent } from './cluster-editor/cluster-editor.component';
import { ClusterListComponent } from './cluster-list/cluster-list.component';

const routes: Routes = [
  {
    path: '',
    component: ClusterListComponent,
    data: {
      title: 'Clusters',
      description: 'Where routes forward traffic, and how Gateway balances and health-checks it.',
      icon: 'clusters',
    } satisfies AdminRouteData,
  },
  {
    path: 'new',
    component: ClusterEditorComponent,
    canActivate: [permissionGuard],
    data: { requiredPermission: GatewayPermission.ApiManage } satisfies AdminRouteData,
  },
  { path: ':id', component: ClusterEditorComponent },
];

@NgModule({
  declarations: [ClusterListComponent, ClusterEditorComponent],
  imports: [
    SharedModule,
    RouterModule.forChild(routes),
    StoreModule.forFeature(CLUSTERS_STATE_NAME, clustersReducer),
    EffectsModule.forFeature([ClustersEffects]),
  ],
  providers: [{ provide: CLUSTERS_SERVICE_TOKEN, useClass: ClustersApiService }],
})
export class ClustersModule {}
