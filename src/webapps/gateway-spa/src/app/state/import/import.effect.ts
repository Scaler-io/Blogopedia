import { Injectable, inject } from '@angular/core';
import { Router } from '@angular/router';
import { Actions, createEffect, ofType } from '@ngrx/effects';
import { catchError, exhaustMap, map, of, switchMap, tap } from 'rxjs';
import { IMPORT_SERVICE_TOKEN } from '../../core/services/interface/import-service.interface';
import { NotifyService } from '../../core/services/notify.service';
import { toErrorMessage } from '../../shared/helpers/api-error';
import { importFailure, previewImport, previewImportSuccess, saveImport, saveImportSuccess } from './import.action';

@Injectable()
export class ImportEffects {
  private readonly actions$ = inject(Actions);
  private readonly importService = inject(IMPORT_SERVICE_TOKEN);
  private readonly notify = inject(NotifyService);
  private readonly router = inject(Router);

  readonly preview$ = createEffect(() =>
    this.actions$.pipe(
      ofType(previewImport),
      switchMap(({ request }) =>
        this.importService.preview(request).pipe(
          map(draft => previewImportSuccess({ draft })),
          catchError(error => of(importFailure({ error: toErrorMessage(error, 'The OpenAPI document could not be read.') }))),
        ),
      ),
    ),
  );

  readonly save$ = createEffect(() =>
    this.actions$.pipe(
      ofType(saveImport),
      exhaustMap(({ draft }) =>
        this.importService.save(draft).pipe(
          map(api => saveImportSuccess({ api })),
          catchError(error => of(importFailure({ error: toErrorMessage(error, 'The draft could not be saved.') }))),
        ),
      ),
    ),
  );

  readonly afterSave$ = createEffect(
    () =>
      this.actions$.pipe(
        ofType(saveImportSuccess),
        tap(({ api }) => {
          this.notify.success(`${api.name} saved as a draft. Review the routes, then publish.`);
          void this.router.navigate(['/apis', api.id]);
        }),
      ),
    { dispatch: false },
  );
}
