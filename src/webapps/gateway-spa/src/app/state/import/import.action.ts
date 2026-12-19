import { createAction, props } from '@ngrx/store';
import { ApiDetail } from '../../core/model/api.model';
import { ImportDraft, ImportPreviewRequest } from '../../core/model/import.model';

export const previewImport = createAction('[Import] Preview', props<{ request: ImportPreviewRequest }>());
export const previewImportSuccess = createAction('[Import] Preview success', props<{ draft: ImportDraft }>());

export const saveImport = createAction('[Import] Save', props<{ draft: ImportDraft }>());
export const saveImportSuccess = createAction('[Import] Save success', props<{ api: ApiDetail }>());

export const importFailure = createAction('[Import] Failure', props<{ error: string }>());
export const resetImport = createAction('[Import] Reset');
