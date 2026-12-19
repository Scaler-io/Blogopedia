import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { AdminRouteData } from '../../core/guards/permission-route-data';

/** Shown to admin-tenant staff who signed in without the Gateway-Admin permissions. */
@Component({
  selector: 'admin-forbidden',
  standalone: false,
  templateUrl: './forbidden.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ForbiddenComponent {
  private readonly authService = inject(AuthService);

  protected readonly page = inject(ActivatedRoute).snapshot.data as AdminRouteData;

  protected signOut(): void {
    this.authService.logout();
  }
}
