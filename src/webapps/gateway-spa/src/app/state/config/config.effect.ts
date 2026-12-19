import { Injectable, inject } from '@angular/core';
import { Actions, createEffect, ofType } from '@ngrx/effects';
import { Store } from '@ngrx/store';
import { catchError, filter, map, of, switchMap, withLatestFrom } from 'rxjs';
import { CONFIG_SERVICE_TOKEN } from '../../core/services/interface/config-service.interface';
import { toErrorMessage } from '../../shared/helpers/api-error';
import {
  loadConfigStatus,
  loadConfigStatusFailure,
  loadConfigStatusSuccess,
  loadEffectiveConfig,
  loadEffectiveConfigFailure,
  loadEffectiveConfigSuccess,
  loadPolicies,
  loadPoliciesFailure,
  loadPoliciesSuccess,
} from './config.action';
import { selectPolicies } from './config.selector';

@Injectable()
export class ConfigEffects {
  private readonly actions$ = inject(Actions);
  private readonly store = inject(Store);
  private readonly configService = inject(CONFIG_SERVICE_TOKEN);

  readonly loadStatus$ = createEffect(() =>
    this.actions$.pipe(
      ofType(loadConfigStatus),
      switchMap(() =>
        this.configService.getStatus().pipe(
          map(status => loadConfigStatusSuccess({ status })),
          catchError(error => of(loadConfigStatusFailure({ error: toErrorMessage(error, 'Gateway status could not be loaded.') }))),
        ),
      ),
    ),
  );

  readonly loadEffective$ = createEffect(() =>
    this.actions$.pipe(
      ofType(loadEffectiveConfig),
      switchMap(() =>
        this.configService.getEffective().pipe(
          map(effective => loadEffectiveConfigSuccess({ effective })),
          catchError(error => of(loadEffectiveConfigFailure({ error: toErrorMessage(error, 'Live config could not be loaded.') }))),
        ),
      ),
    ),
  );

  readonly loadPolicies$ = createEffect(() =>
    this.actions$.pipe(
      ofType(loadPolicies),
      withLatestFrom(this.store.select(selectPolicies)),
      filter(([, policies]) => !policies),
      switchMap(() =>
        this.configService.getPolicies().pipe(
          map(policies => loadPoliciesSuccess({ policies })),
          catchError(error => of(loadPoliciesFailure({ error: toErrorMessage(error, 'Policies could not be loaded.') }))),
        ),
      ),
    ),
  );
}
