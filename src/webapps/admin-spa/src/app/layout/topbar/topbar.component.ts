import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { Store } from '@ngrx/store';
import { AuthService } from '../../core/auth/auth.service';
import { getInitials } from '../../shared/helpers/initials';
import { selectAuthUser } from '../../state/auth/auth.selector';
import { toggleSidenav } from '../../state/sidenav/sidenav.action';

@Component({
  selector: 'admin-topbar',
  standalone: false,
  templateUrl: './topbar.component.html',
  styleUrl: './topbar.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TopbarComponent {
  private readonly store = inject(Store);
  private readonly authService = inject(AuthService);

  protected readonly user = this.store.selectSignal(selectAuthUser);
  protected readonly initials = computed(() => getInitials(this.user()?.name));
  protected readonly today = new Date();

  protected toggleSidenav(): void {
    this.store.dispatch(toggleSidenav());
  }

  /** The account center is an Identity Server page. The SPA only links to it. */
  protected openAccountCenter(): void {
    this.authService.openAccountManage();
  }

  protected signOut(): void {
    this.authService.logout();
  }
}
