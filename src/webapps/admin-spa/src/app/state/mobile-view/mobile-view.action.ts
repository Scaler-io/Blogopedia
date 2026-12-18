import { createAction, props } from '@ngrx/store';

export const setMobileView = createAction(
  '[Mobile view] Set mobile view',
  props<{ isMobile: boolean }>(),
);
