import { createReducer, on } from '@ngrx/store';
import { ImportDraft } from '../../core/model/import.model';
import {
  importFailure,
  previewImport,
  previewImportSuccess,
  resetImport,
  saveImport,
  saveImportSuccess,
} from './import.action';

export const IMPORT_STATE_NAME = 'import';

export interface ImportState {
  draft: ImportDraft | null;
  isPreviewing: boolean;
  isSaving: boolean;
  error: string | null;
}

export const initialImportState: ImportState = {
  draft: null,
  isPreviewing: false,
  isSaving: false,
  error: null,
};

export const importReducer = createReducer(
  initialImportState,
  on(previewImport, (state): ImportState => ({ ...state, draft: null, isPreviewing: true, error: null })),
  on(previewImportSuccess, (state, { draft }): ImportState => ({ ...state, draft, isPreviewing: false })),
  on(saveImport, (state): ImportState => ({ ...state, isSaving: true, error: null })),
  on(saveImportSuccess, (): ImportState => initialImportState),
  on(importFailure, (state, { error }): ImportState => ({ ...state, isPreviewing: false, isSaving: false, error })),
  on(resetImport, (): ImportState => initialImportState),
);
