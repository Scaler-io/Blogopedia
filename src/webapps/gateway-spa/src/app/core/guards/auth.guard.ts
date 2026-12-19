import { inject } from '@angular/core';
import { CanActivateFn } from '@angular/router';
import { map } from 'rxjs';
import { AuthManagerService } from '../auth/auth-manager.service';
import { AuthService } from '../auth/auth.service';

/** Sends unauthenticated visitors to the Identity Server admin login page. */
export const authGuard: CanActivateFn = (_route, state) => {
  const authManager = inject(AuthManagerService);
  const authService = inject(AuthService);

  return authManager.initializeAuthentication().pipe(
    map(isAuthenticated => {
      if (!isAuthenticated) {
        authManager.saveReturnUrl(state.url);
        authService.login();
      }
      return isAuthenticated;
    }),
  );
};
