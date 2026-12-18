import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { DASHBOARD_NAV_ITEM, flattenNavLinks } from './core/constants/navigation.constants';
import { AdminRouteData } from './core/guards/permission-route-data';
import { authGuard } from './core/guards/auth.guard';
import { permissionGuard } from './core/guards/permission.guard';
import { ShellComponent } from './layout/shell/shell.component';

const loadComingSoon = () =>
  import('./features/coming-soon/coming-soon.module').then(m => m.ComingSoonModule);

/** Every menu entry except the dashboard opens the placeholder screen until its feature exists. */
const placeholderRoutes: Routes = flattenNavLinks()
  .filter(item => item.id !== DASHBOARD_NAV_ITEM.id)
  .map(item => ({
    path: item.link!.replace(/^\//, ''),
    loadChildren: loadComingSoon,
    canActivate: [permissionGuard],
    data: { title: item.label, icon: item.icon, requiredPermission: item.requiredPermission } satisfies AdminRouteData,
  }));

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
          description: 'Monitor editorial submissions, publishing pace, and reader growth.',
          icon: DASHBOARD_NAV_ITEM.icon,
        } satisfies AdminRouteData,
      },
      ...placeholderRoutes,
      { path: '**', redirectTo: 'dashboard' },
    ],
  },
];

@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule],
})
export class AppRoutingModule {}
