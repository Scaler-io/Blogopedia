import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { filter, map, startWith } from 'rxjs';
import { pageTransition } from '../../shared/animations/admin.animations';

/** Authenticated chrome: sidebar, topbar, and the routed screen. Screens render their own page header. */
@Component({
  selector: 'admin-shell',
  standalone: false,
  templateUrl: './shell.component.html',
  styleUrl: './shell.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  animations: [pageTransition],
})
export class ShellComponent {
  private readonly router = inject(Router);

  /** Path without query or fragment. A new value plays the page transition. */
  protected readonly pageKey = toSignal(
    this.router.events.pipe(
      filter(event => event instanceof NavigationEnd),
      startWith(null),
      map(() => this.router.url.split(/[?#]/)[0]),
    ),
    { initialValue: '' },
  );
}
