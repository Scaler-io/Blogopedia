import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideAnimationsAsync } from '@angular/platform-browser/animations/async';
import { provideMockStore } from '@ngrx/store/testing';
import { GatewayPermission } from '../../core/auth/permissions.constants';
import { AppMaterialModule } from '../../app-material.module';
import { AuthService } from '../../core/auth/auth.service';
import { SidebarModule } from './sidebar.module';
import { SidebarComponent } from './sidebar.component';

describe('SidebarComponent', () => {
  const logout = vi.fn();

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SidebarModule, AppMaterialModule],
      providers: [
        provideZonelessChangeDetection(),
        provideRouter([]),
        provideAnimationsAsync('noop'),
        { provide: AuthService, useValue: { logout } },
        provideMockStore({
          initialState: {
            auth: {
              isAuthenticated: true,
              isInitialized: true,
              user: {
                sub: '1',
                name: 'Ada Lovelace',
                email: 'ada@blogopedia.test',
                tenant: 'admin',
                roles: ['Gateway-Admin'],
                permissions: [GatewayPermission.ConfigRead],
              },
            },
            sidenav: { expanded: true },
            mobileView: { isMobile: false },
          },
        }),
      ],
    }).compileComponents();
  });

  it('renders the account and only the permitted menu entries', async () => {
    const fixture = TestBed.createComponent(SidebarComponent);
    await fixture.whenStable();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).toContain('Ada Lovelace');
    expect(text).toContain('Gateway-Admin');
    expect(text).toContain('Dashboard');
    expect(text).toContain('Subscriptions');
    expect(text).not.toContain('Import from OpenAPI');
  });

  it('signs out through the auth service', async () => {
    const fixture = TestBed.createComponent(SidebarComponent);
    await fixture.whenStable();

    (fixture.nativeElement as HTMLElement).querySelector<HTMLButtonElement>('.sidenav__signout')?.click();

    expect(logout).toHaveBeenCalled();
  });
});
