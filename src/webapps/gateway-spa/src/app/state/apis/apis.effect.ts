import { Injectable, inject } from '@angular/core';
import { Router } from '@angular/router';
import { Actions, createEffect, ofType } from '@ngrx/effects';
import { Observable, catchError, map, mergeMap, of, switchMap, tap } from 'rxjs';
import { Action } from '@ngrx/store';
import { APIS_SERVICE_TOKEN } from '../../core/services/interface/apis-service.interface';
import { NotifyService } from '../../core/services/notify.service';
import { toErrorMessage } from '../../shared/helpers/api-error';
import {
  apiChanged,
  apisFailure,
  createApi,
  createApiSuccess,
  deleteApi,
  deleteApiSuccess,
  deleteRoute,
  deleteRouteSuccess,
  disableApi,
  loadApi,
  loadApiSubscriptions,
  loadApiSubscriptionsSuccess,
  loadApiSuccess,
  loadApis,
  loadApisSuccess,
  publishApi,
  reimportApi,
  reimportApiSuccess,
  saveRoute,
  saveRouteSuccess,
  updateApi,
} from './apis.action';

@Injectable()
export class ApisEffects {
  private readonly actions$ = inject(Actions);
  private readonly apisService = inject(APIS_SERVICE_TOKEN);
  private readonly notify = inject(NotifyService);
  private readonly router = inject(Router);

  readonly loadApis$ = createEffect(() =>
    this.actions$.pipe(
      ofType(loadApis),
      switchMap(({ query }) =>
        this.apisService.list(query).pipe(
          map(page => loadApisSuccess({ page })),
          this.fail('APIs could not be loaded.'),
        ),
      ),
    ),
  );

  readonly loadApi$ = createEffect(() =>
    this.actions$.pipe(
      ofType(loadApi),
      switchMap(({ id }) =>
        this.apisService.get(id).pipe(
          map(api => loadApiSuccess({ api })),
          this.fail('The API could not be loaded.'),
        ),
      ),
    ),
  );

  readonly loadSubscriptions$ = createEffect(() =>
    this.actions$.pipe(
      ofType(loadApiSubscriptions),
      switchMap(({ id }) =>
        this.apisService.listSubscriptions(id).pipe(
          map(subscriptions => loadApiSubscriptionsSuccess({ subscriptions })),
          this.fail('Subscriptions for this API could not be loaded.'),
        ),
      ),
    ),
  );

  readonly createApi$ = createEffect(() =>
    this.actions$.pipe(
      ofType(createApi),
      mergeMap(({ request }) =>
        this.apisService.create(request).pipe(
          map(api => createApiSuccess({ api })),
          this.fail('The API could not be created.'),
        ),
      ),
    ),
  );

  readonly updateApi$ = createEffect(() =>
    this.actions$.pipe(
      ofType(updateApi),
      mergeMap(({ id, request }) =>
        this.apisService.update(id, request).pipe(
          map(api => apiChanged({ api, message: 'API saved.' })),
          this.fail('The API could not be saved.'),
        ),
      ),
    ),
  );

  readonly publishApi$ = createEffect(() =>
    this.actions$.pipe(
      ofType(publishApi),
      mergeMap(({ id }) =>
        this.apisService.publish(id).pipe(
          map(api => apiChanged({ api, message: 'API published. Gateway picks it up on the next refresh.' })),
          this.fail('The API could not be published.'),
        ),
      ),
    ),
  );

  readonly disableApi$ = createEffect(() =>
    this.actions$.pipe(
      ofType(disableApi),
      mergeMap(({ id }) =>
        this.apisService.disable(id).pipe(
          map(api => apiChanged({ api, message: 'API disabled. Its routes stop serving on the next refresh.' })),
          this.fail('The API could not be disabled.'),
        ),
      ),
    ),
  );

  readonly deleteApi$ = createEffect(() =>
    this.actions$.pipe(
      ofType(deleteApi),
      mergeMap(({ id }) =>
        this.apisService.delete(id).pipe(
          map(() => deleteApiSuccess({ id })),
          this.fail('The API could not be deleted.'),
        ),
      ),
    ),
  );

  readonly saveRoute$ = createEffect(() =>
    this.actions$.pipe(
      ofType(saveRoute),
      mergeMap(({ apiId, id, request }) =>
        (id ? this.apisService.updateRoute(apiId, id, request) : this.apisService.createRoute(apiId, request)).pipe(
          map(route => saveRouteSuccess({ route })),
          this.fail('The route could not be saved.'),
        ),
      ),
    ),
  );

  readonly deleteRoute$ = createEffect(() =>
    this.actions$.pipe(
      ofType(deleteRoute),
      mergeMap(({ apiId, id }) =>
        this.apisService.deleteRoute(apiId, id).pipe(
          map(() => deleteRouteSuccess({ apiId, id })),
          this.fail('The route could not be deleted.'),
        ),
      ),
    ),
  );

  readonly reimport$ = createEffect(() =>
    this.actions$.pipe(
      ofType(reimportApi),
      mergeMap(({ id, request }) =>
        this.apisService.reimport(id, request).pipe(
          map(diff => reimportApiSuccess({ diff })),
          this.fail('The OpenAPI document could not be re-imported.'),
        ),
      ),
    ),
  );

  /** Route changes and applied re-imports refresh the stored API so the screen matches gateway_db. */
  readonly reloadAfterRouteChange$ = createEffect(() =>
    this.actions$.pipe(
      ofType(saveRouteSuccess, deleteRouteSuccess, reimportApiSuccess),
      map(action => {
        if (action.type === saveRouteSuccess.type) {
          return loadApi({ id: action.route.apiId });
        }
        return loadApi({ id: action.type === reimportApiSuccess.type ? action.diff.apiId : action.apiId });
      }),
    ),
  );

  readonly notify$ = createEffect(
    () =>
      this.actions$.pipe(
        ofType(apiChanged, createApiSuccess, deleteApiSuccess, saveRouteSuccess, deleteRouteSuccess),
        tap(action => {
          switch (action.type) {
            case apiChanged.type:
              this.notify.success(action.message);
              break;
            case createApiSuccess.type:
              this.notify.success('API created as a draft.');
              break;
            case deleteApiSuccess.type:
              this.notify.success('API deleted.');
              break;
            case saveRouteSuccess.type:
              this.notify.success(`Route ${action.route.routeId} saved.`);
              break;
            default:
              this.notify.success('Route deleted.');
          }
        }),
      ),
    { dispatch: false },
  );

  readonly navigate$ = createEffect(
    () =>
      this.actions$.pipe(
        ofType(createApiSuccess, deleteApiSuccess),
        tap(action =>
          void this.router.navigate(action.type === createApiSuccess.type ? ['/apis', action.api.id] : ['/apis']),
        ),
      ),
    { dispatch: false },
  );

  private fail(fallback: string) {
    return (source: Observable<Action>): Observable<Action> =>
      source.pipe(catchError(error => of(apisFailure({ error: toErrorMessage(error, fallback) }))));
  }
}
