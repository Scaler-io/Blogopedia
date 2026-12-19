import { ChangeDetectionStrategy, Component, OnInit, inject } from '@angular/core';
import { Router } from '@angular/router';
import { AuthManagerService } from '../../core/auth/auth-manager.service';
import { AuthService } from '../../core/auth/auth.service';

/** Landing route for the OIDC redirect. Finishes the code exchange, then opens the saved screen. */
@Component({
  selector: 'admin-auth-callback',
  standalone: false,
  templateUrl: './auth-callback.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AuthCallbackComponent implements OnInit {
  private readonly authManager = inject(AuthManagerService);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  ngOnInit(): void {
    this.authManager.initializeAuthentication().subscribe(isAuthenticated => {
      if (isAuthenticated) {
        void this.router.navigateByUrl(this.authManager.consumeReturnUrl(), { replaceUrl: true });
      } else {
        this.authService.login();
      }
    });
  }
}
