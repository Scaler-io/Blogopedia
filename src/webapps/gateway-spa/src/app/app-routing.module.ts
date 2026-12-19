import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { GatewayPermission } from './core/auth/permissions.constants';
import { DASHBOARD_NAV_ITEM } from './core/constants/navigation.constants';
import { AdminRouteData } from './core/guards/permission-route-data';
import { authGuard } from './core/guards/auth.guard';
import { permissionGuard } from './core/guards/permission.guard';
import { ShellComponent } from './layout/shell/shell.component';

const routes: Routes = [
  {
    path: 'auth/callback',
    loadChildren: () => import('./features/auth-callback/auth-callback.module').then(m => m.AuthCallbackModule),
  },
  {
    path: '',
    component: ShellComponent,
    canActivate: [authGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      {
        path: 'dashboard',
        loadChildren: () => import('./features/dashboard/dashboard.module').then(m => m.DashboardModule),
        canActivate: [permissionGuard],
        data: {
          title: DASHBOARD_NAV_ITEM.label,
          description: 'Compare stored and live gateway config, and see what is onboarded.',
          icon: DASHBOARD_NAV_ITEM.icon,
          requiredPermission: GatewayPermission.ConfigRead,
        } satisfies AdminRouteData,
      },
      {
        path: 'apis',
        loadChildren: () => import('./features/apis/apis.module').then(m => m.ApisModule),
        canActivate: [permissionGuard],
        data: { requiredPermission: GatewayPermission.ConfigRead } satisfies AdminRouteData,
      },
      {
        path: 'import',
        loadChildren: () => import('./features/import/import.module').then(m => m.ImportModule),
        canActivate: [permissionGuard],
        data: {
          title: 'Import from OpenAPI',
          description: 'Paste a service OpenAPI URL. Gateway drafts the cluster and routes for you to review.',
          icon: 'import',
          requiredPermission: GatewayPermission.ApiManage,
        } satisfies AdminRouteData,
      },
      {
        path: 'clusters',
        loadChildren: () => import('./features/clusters/clusters.module').then(m => m.ClustersModule),
        canActivate: [permissionGuard],
        data: { requiredPermission: GatewayPermission.ConfigRead } satisfies AdminRouteData,
      },
      {
        path: 'subscriptions',
        loadChildren: () => import('./features/subscriptions/subscriptions.module').then(m => m.SubscriptionsModule),
        canActivate: [permissionGuard],
        data: { requiredPermission: GatewayPermission.ConfigRead } satisfies AdminRouteData,
      },
      {
        path: 'forbidden',
        loadChildren: () => import('./features/forbidden/forbidden.module').then(m => m.ForbiddenModule),
        data: {
          title: 'No gateway access',
          icon: 'shield',
        } satisfies AdminRouteData,
      },
      { path: '**', redirectTo: 'dashboard' },
    ],
  },
];

@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule],
})
export class AppRoutingModule {}
