import { createAction, props } from '@ngrx/store';

export const toggleSidenav = createAction('[Sidenav] Toggle');

export const setSidenavExpanded = createAction(
  '[Sidenav] Set expanded',
  props<{ expanded: boolean }>(),
);
