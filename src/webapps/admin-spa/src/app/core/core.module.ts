import { HTTP_INTERCEPTORS, provideHttpClient, withInterceptorsFromDi } from '@angular/common/http';
import { NgModule, provideAppInitializer } from '@angular/core';
import { AuthModule } from 'angular-auth-oidc-client';
import { environment } from '../../environments/environment';
import { AuthInterceptor } from './auth/auth.interceptor';
import { registerAdminIcons } from './icons/register-admin-icons';

@NgModule({
  imports: [
    AuthModule.forRoot({
      config: {
        authority: environment.oidc.authority,
        redirectUrl: `${window.location.origin}${environment.oidc.callbackPath}`,
        postLogoutRedirectUri: window.location.origin,
        clientId: environment.oidc.clientId,
        scope: environment.oidc.scope,
        responseType: 'code',
        silentRenew: true,
        useRefreshToken: true,
        autoUserInfo: true,
        renewTimeBeforeTokenExpiresInSeconds: 30,
      },
    }),
  ],
  providers: [
    provideHttpClient(withInterceptorsFromDi()),
    { provide: HTTP_INTERCEPTORS, useClass: AuthInterceptor, multi: true },
    provideAppInitializer(registerAdminIcons),
  ],
  exports: [AuthModule],
})
export class CoreModule {}
