import { createReducer, on } from '@ngrx/store';
import { setMobileView } from '../mobile-view/mobile-view.action';
import { setSidenavExpanded, toggleSidenav } from './sidenav.action';

export const SIDENAV_STATE_NAME = 'sidenav';

export interface SidenavState {
  expanded: boolean;
}

export const initialSidenavState: SidenavState = { expanded: true };

export const sidenavReducer = createReducer(
  initialSidenavState,
  on(toggleSidenav, (state): SidenavState => ({ expanded: !state.expanded })),
  on(setSidenavExpanded, (_, { expanded }): SidenavState => ({ expanded })),
  // Phones start with the menu closed, larger screens with the rail open.
  on(setMobileView, (_, { isMobile }): SidenavState => ({ expanded: !isMobile })),
);
