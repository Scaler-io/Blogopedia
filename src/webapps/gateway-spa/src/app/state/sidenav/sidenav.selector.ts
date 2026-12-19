import { createFeatureSelector, createSelector } from '@ngrx/store';
import { SIDENAV_STATE_NAME, SidenavState } from './sidenav.reducer';

const selectSidenavState = createFeatureSelector<SidenavState>(SIDENAV_STATE_NAME);

export const selectSidenavExpanded = createSelector(selectSidenavState, state => state.expanded);
