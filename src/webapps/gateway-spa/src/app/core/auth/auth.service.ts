import { Injectable, inject } from '@angular/core';
import { LoginResponse, OidcSecurityService } from 'angular-auth-oidc-client';
import { Observable, catchError, map, of } from 'rxjs';
import { environment } from '../../../environments/environment';

const UNAUTHENTICATED: LoginResponse = {
  isAuthenticated: false,
  userData: null,
  accessToken: '',
  idToken: '',
};

/** Thin wrapper over the OIDC client. Login, logout, and account pages all live on Identity Server. */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly oidc = inject(OidcSecurityService);

  checkAuth(): Observable<LoginResponse> {
    return this.oidc.checkAuth().pipe(
      catchError(() => of({ ...UNAUTHENTICATED, errorMessage: 'Authentication check failed' })),
    );
  }

  /** Starts the authorization code flow. Identity Server shows the admin login page. */
  login(): void {
    this.oidc.authorize();
  }

  logout(): void {
    this.oidc
      .logoffAndRevokeTokens()
      .pipe(catchError(() => this.oidc.logoff()))
      .subscribe({
        error: () => {
          this.oidc.logoffLocal();
          window.location.assign('/');
        },
      });
  }

  getAccessToken(): Observable<string> {
    return this.oidc.getAccessToken();
  }

  /** Decoded access token claims. The access token carries the role and permission claims. */
  getAccessTokenClaims(): Observable<Record<string, unknown>> {
    return this.oidc.getPayloadFromAccessToken().pipe(
      map(payload => (payload && typeof payload === 'object' ? (payload as Record<string, unknown>) : {})),
      catchError(() => of({})),
    );
  }

  hasRefreshToken(): Observable<boolean> {
    return this.oidc.getRefreshToken().pipe(
      map(token => !!token),
      catchError(() => of(false)),
    );
  }

  refreshSession(): Observable<LoginResponse> {
    return this.oidc.forceRefreshSession().pipe(
      catchError(() => of({ ...UNAUTHENTICATED, errorMessage: 'Token refresh failed' })),
    );
  }

  /** Identity Server account center for the signed-in admin. */
  getAccountManageUrl(): string {
    return new URL(environment.identity.accountManagePath, environment.oidc.authority).toString();
  }

  openAccountManage(): void {
    const url = new URL(this.getAccountManageUrl());
    url.searchParams.set('returnUrl', window.location.href);
    window.location.assign(url.toString());
  }
}
