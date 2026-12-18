import { createFeatureSelector, createSelector } from '@ngrx/store';
import { MOBILE_VIEW_STATE_NAME, MobileViewState } from './mobile-view.reducer';

const selectMobileViewState = createFeatureSelector<MobileViewState>(MOBILE_VIEW_STATE_NAME);

export const selectIsMobileView = createSelector(selectMobileViewState, state => state.isMobile);
