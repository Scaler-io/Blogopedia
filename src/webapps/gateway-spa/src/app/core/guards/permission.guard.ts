import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { Store } from '@ngrx/store';
import { map, switchMap, take } from 'rxjs';
import { AuthManagerService } from '../auth/auth-manager.service';
import { hasPermission } from '../auth/permissions';
import { selectAuthPermissions } from '../../state/auth/auth.selector';
import { AdminRouteData } from './permission-route-data';

/** Opens the route only when the user holds `data.requiredPermission`. Others land on the no-access screen. */
export const permissionGuard: CanActivateFn = route => {
  const store = inject(Store);
  const router = inject(Router);
  const authManager = inject(AuthManagerService);
  const { requiredPermission } = route.data as AdminRouteData;

  return authManager.initializeAuthentication().pipe(
    switchMap(isAuthenticated =>
      store.select(selectAuthPermissions).pipe(
        take(1),
        map(permissions =>
          isAuthenticated && hasPermission(permissions, requiredPermission) ? true : router.createUrlTree(['/forbidden']),
        ),
      ),
    ),
  );
};
