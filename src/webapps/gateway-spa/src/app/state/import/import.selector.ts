import { createFeatureSelector, createSelector } from '@ngrx/store';
import { IMPORT_STATE_NAME, ImportState } from './import.reducer';

const selectImportState = createFeatureSelector<ImportState>(IMPORT_STATE_NAME);

export const selectImportDraft = createSelector(selectImportState, state => state.draft);
export const selectImportPreviewing = createSelector(selectImportState, state => state.isPreviewing);
export const selectImportSaving = createSelector(selectImportState, state => state.isSaving);
export const selectImportError = createSelector(selectImportState, state => state.error);
