import { Injectable, inject } from '@angular/core';
import { Store } from '@ngrx/store';
import { LoginResponse } from 'angular-auth-oidc-client';
import { Observable, map, of, shareReplay, switchMap, tap } from 'rxjs';
import { mapAuthUser } from '../mappers/auth-user.mapper';
import { clearAuthState, setAuthState } from '../../state/auth/auth.action';
import { AuthService } from './auth.service';

const RETURN_URL_KEY = 'blogopedia.gateway.returnUrl';
const DEFAULT_RETURN_URL = '/dashboard';

/** Runs the OIDC check once per page load and publishes the result to the store. */
@Injectable({ providedIn: 'root' })
export class AuthManagerService {
  private readonly authService = inject(AuthService);
  private readonly store = inject(Store);

  private authentication$?: Observable<boolean>;

  /** Emits true when the browser holds a valid admin session. Does not redirect. */
  initializeAuthentication(): Observable<boolean> {
    this.authentication$ ??= this.authService.checkAuth().pipe(
      switchMap(response => (response.isAuthenticated ? of(response) : this.tryRefresh())),
      switchMap(response => this.publish(response)),
      shareReplay(1),
    );
    return this.authentication$;
  }

  /** Remembers where the user was heading before the redirect to Identity Server. */
  saveReturnUrl(url: string): void {
    if (url && !url.startsWith('/auth/callback')) {
      sessionStorage.setItem(RETURN_URL_KEY, url);
    }
  }

  consumeReturnUrl(): string {
    const url = sessionStorage.getItem(RETURN_URL_KEY);
    sessionStorage.removeItem(RETURN_URL_KEY);
    return url || DEFAULT_RETURN_URL;
  }

  private tryRefresh(): Observable<LoginResponse> {
    return this.authService.hasRefreshToken().pipe(
      switchMap(hasToken => (hasToken ? this.authService.refreshSession() : of(response(false)))),
    );
  }

  private publish(loginResponse: LoginResponse): Observable<boolean> {
    if (!loginResponse.isAuthenticated) {
      this.store.dispatch(clearAuthState());
      return of(false);
    }

    return this.authService.getAccessTokenClaims().pipe(
      map(claims => mapAuthUser({ ...claims, ...(loginResponse.userData ?? {}) })),
      tap(user => this.store.dispatch(user ? setAuthState({ user }) : clearAuthState())),
      map(user => !!user),
    );
  }
}

function response(isAuthenticated: boolean): LoginResponse {
  return { isAuthenticated, userData: null, accessToken: '', idToken: '' };
}
