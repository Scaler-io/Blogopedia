import { HttpErrorResponse, HttpEvent, HttpHandler, HttpInterceptor, HttpRequest } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, switchMap, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthService } from './auth.service';

/** Adds the access token to Gateway calls only. Identity Server calls are never touched. */
@Injectable()
export class AuthInterceptor implements HttpInterceptor {
  private readonly authService = inject(AuthService);

  intercept(request: HttpRequest<unknown>, next: HttpHandler): Observable<HttpEvent<unknown>> {
    if (!request.url.startsWith(environment.gatewayBaseUrl)) {
      return next.handle(request);
    }

    return this.authService.getAccessToken().pipe(
      switchMap(token =>
        next.handle(token ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : request),
      ),
      catchError((error: unknown) => {
        if (error instanceof HttpErrorResponse && error.status === 401) {
          this.authService.login();
        }
        return throwError(() => error);
      }),
    );
  }
}
