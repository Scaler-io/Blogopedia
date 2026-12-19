import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Store } from '@ngrx/store';
import { AuthService } from '../../core/auth/auth.service';
import { filterNavItems } from '../../core/auth/permissions';
import { NAVIGATION } from '../../core/constants/navigation.constants';
import { getInitials } from '../../shared/helpers/initials';
import { selectAuthPermissions, selectAuthUser } from '../../state/auth/auth.selector';
import { selectIsMobileView } from '../../state/mobile-view/mobile-view.selector';
import { setSidenavExpanded, toggleSidenav } from '../../state/sidenav/sidenav.action';
import { selectSidenavExpanded } from '../../state/sidenav/sidenav.selector';

@Component({
  selector: 'admin-sidebar',
  standalone: false,
  templateUrl: './sidebar.component.html',
  styleUrl: './sidebar.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SidebarComponent {
  private readonly store = inject(Store);
  private readonly authService = inject(AuthService);

  protected readonly user = this.store.selectSignal(selectAuthUser);
  private readonly permissions = this.store.selectSignal(selectAuthPermissions);
  private readonly isMobile = this.store.selectSignal(selectIsMobileView);
  private readonly expanded = this.store.selectSignal(selectSidenavExpanded);

  protected readonly items = computed(() => filterNavItems(NAVIGATION, this.permissions()));
  protected readonly initials = computed(() => getInitials(this.user()?.name));
  /** Desktop rail shows icons only. */
  protected readonly collapsedRail = computed(() => !this.isMobile() && !this.expanded());
  /** Phones show the menu as an overlay. */
  protected readonly mobileOpen = computed(() => this.isMobile() && this.expanded());
  protected readonly openGroupId = signal<string | null>(null);

  protected onGroupToggle(groupId: string): void {
    if (this.collapsedRail()) {
      this.store.dispatch(setSidenavExpanded({ expanded: true }));
      this.openGroupId.set(groupId);
      return;
    }
    this.openGroupId.update(current => (current === groupId ? null : groupId));
  }

  protected onNavigate(): void {
    if (this.isMobile() && this.expanded()) {
      this.store.dispatch(toggleSidenav());
    }
  }

  protected onBackdropClick(): void {
    this.onNavigate();
  }

  protected signOut(): void {
    this.authService.logout();
  }
}
