import {
  animate,
  animateChild,
  group,
  query,
  stagger,
  style,
  transition,
  trigger,
} from '@angular/animations';

/** Shared timings so every screen moves at the same pace. */
const EASE_OUT = '240ms cubic-bezier(0.2, 0, 0, 1)';
const STAGGER_MS = 60;

/** Routed screen fades and rises in when the route key changes (and on first load). */
export const pageTransition = trigger('pageTransition', [
  transition('* => *', [
    style({ opacity: 0, transform: 'translateY(8px)' }),
    // Angular blocks child triggers while a parent animates, so run them together explicitly.
    group([
      animate(EASE_OUT, style({ opacity: 1, transform: 'none' })),
      query('@*', animateChild(), { optional: true }),
    ]),
  ]),
]);

/**
 * Descendants with the `reveal` class appear one after another.
 * Bind the trigger to a value that changes when the content arrives, such as a list length.
 * Pass `{ value, params: { delay: 120 } }` to start a later group after an earlier one.
 */
export const staggerIn = trigger('staggerIn', [
  transition(
    '* => *',
    [
      query(
        '.reveal',
        [
          style({ opacity: 0, transform: 'translateY(12px)' }),
          stagger(
            STAGGER_MS,
            animate('240ms {{ delay }}ms cubic-bezier(0.2, 0, 0, 1)', style({ opacity: 1, transform: 'none' })),
          ),
        ],
        { optional: true },
      ),
    ],
    { params: { delay: 0 } },
  ),
]);

/** A single element fades and rises in when it is added. */
export const fadeIn = trigger('fadeIn', [
  transition(':enter', [
    style({ opacity: 0, transform: 'translateY(8px)' }),
    animate(EASE_OUT, style({ opacity: 1, transform: 'none' })),
  ]),
]);

/** Height-based expand and collapse for sidebar groups and similar panels. */
export const expandCollapse = trigger('expandCollapse', [
  transition(':enter', [
    style({ height: 0, opacity: 0, overflow: 'hidden' }),
    animate('200ms ease-out', style({ height: '*', opacity: 1 })),
  ]),
  transition(':leave', [
    style({ overflow: 'hidden' }),
    animate('160ms ease-in', style({ height: 0, opacity: 0 })),
  ]),
]);
