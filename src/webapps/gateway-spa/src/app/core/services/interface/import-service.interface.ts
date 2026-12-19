import { InjectionToken } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiDetail } from '../../model/api.model';
import { ImportDraft, ImportPreviewRequest } from '../../model/import.model';

export interface IImportService {
  preview(request: ImportPreviewRequest): Observable<ImportDraft>;
  save(draft: ImportDraft): Observable<ApiDetail>;
}

export const IMPORT_SERVICE_TOKEN = new InjectionToken<IImportService>('ImportService');
