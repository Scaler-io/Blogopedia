import { BreakpointObserver } from '@angular/cdk/layout';
import { Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Store } from '@ngrx/store';
import { map } from 'rxjs';
import { setMobileView } from './state/mobile-view/mobile-view.action';

/** Phone breakpoint from the design system (`$bp-breakpoint-md`, 576px). */
const MOBILE_QUERY = '(max-width: 575.98px)';

@Component({
  selector: 'admin-root',
  standalone: false,
  styleUrl: './app.component.scss',
  templateUrl: './app.component.html',
})
export class App implements OnInit {
  private readonly store = inject(Store);
  private readonly breakpointObserver = inject(BreakpointObserver);
  private readonly destroyRef = inject(DestroyRef);

  ngOnInit(): void {
    this.breakpointObserver
      .observe(MOBILE_QUERY)
      .pipe(
        map(state => state.matches),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(isMobile => this.store.dispatch(setMobileView({ isMobile })));
  }
}
