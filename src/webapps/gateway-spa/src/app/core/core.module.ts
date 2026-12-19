import { HTTP_INTERCEPTORS, provideHttpClient, withInterceptorsFromDi } from '@angular/common/http';
import { NgModule, provideAppInitializer } from '@angular/core';
import { AuthModule } from 'angular-auth-oidc-client';
import { environment } from '../../environments/environment';
import { AuthInterceptor } from './auth/auth.interceptor';
import { registerAdminIcons } from './icons/register-admin-icons';
import { ConfigApiService } from './services/api/config-api.service';
import { CONFIG_SERVICE_TOKEN } from './services/interface/config-service.interface';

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
    // Root because the config slice and policy catalog are shared by every feature.
    { provide: CONFIG_SERVICE_TOKEN, useClass: ConfigApiService },
  ],
  exports: [AuthModule],
})
export class CoreModule {}
