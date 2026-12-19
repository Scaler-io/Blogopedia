import { createSelector, createSlice, type PayloadAction } from '@reduxjs/toolkit';

export interface UiToast {
  id: string;
  tone: 'info' | 'success' | 'danger';
  message: string;
}

export interface UiState {
  mobileNavOpen: boolean;
  toasts: UiToast[];
}

export const initialUiState: UiState = {
  mobileNavOpen: false,
  toasts: [],
};

export const uiSlice = createSlice({
  name: 'ui',
  initialState: initialUiState,
  reducers: {
    setMobileNavOpen(state, action: PayloadAction<boolean>) {
      state.mobileNavOpen = action.payload;
    },
    toggleMobileNav(state) {
      state.mobileNavOpen = !state.mobileNavOpen;
    },
    pushToast(state, action: PayloadAction<UiToast>) {
      state.toasts.push(action.payload);
    },
    dismissToast(state, action: PayloadAction<string>) {
      state.toasts = state.toasts.filter((toast) => toast.id !== action.payload);
    },
  },
});

export const { setMobileNavOpen, toggleMobileNav, pushToast, dismissToast } = uiSlice.actions;

const selectUiBranch = (state: { ui: UiState }) => state.ui;

export const selectMobileNavOpen = createSelector([selectUiBranch], (ui) => ui.mobileNavOpen);

export const selectToasts = createSelector([selectUiBranch], (ui) => ui.toasts);
