import { createReducer, on } from '@ngrx/store';
import { setMobileView } from './mobile-view.action';

export const MOBILE_VIEW_STATE_NAME = 'mobileView';

export interface MobileViewState {
  isMobile: boolean;
}

export const initialMobileViewState: MobileViewState = { isMobile: false };

export const mobileViewReducer = createReducer(
  initialMobileViewState,
  on(setMobileView, (_, { isMobile }): MobileViewState => ({ isMobile })),
);
