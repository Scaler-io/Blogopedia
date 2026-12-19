import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiDetail } from '../../model/api.model';
import { ImportDraft, ImportPreviewRequest } from '../../model/import.model';
import { IImportService } from '../interface/import-service.interface';
import { GATEWAY_MANAGEMENT_URL } from './gateway-api.constants';

const IMPORT_URL = `${GATEWAY_MANAGEMENT_URL}/apis/import`;

@Injectable()
export class ImportApiService implements IImportService {
  private readonly http = inject(HttpClient);

  preview(request: ImportPreviewRequest): Observable<ImportDraft> {
    return this.http.post<ImportDraft>(`${IMPORT_URL}/preview`, request);
  }

  save(draft: ImportDraft): Observable<ApiDetail> {
    return this.http.post<ApiDetail>(IMPORT_URL, draft);
  }
}
