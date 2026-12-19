import { Injectable, inject } from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { Router } from '@angular/router';
import { Actions, createEffect, ofType } from '@ngrx/effects';
import { Action } from '@ngrx/store';
import { Observable, catchError, map, mergeMap, of, switchMap, tap } from 'rxjs';
import { APIS_SERVICE_TOKEN } from '../../core/services/interface/apis-service.interface';
import { SUBSCRIPTIONS_SERVICE_TOKEN } from '../../core/services/interface/subscriptions-service.interface';
import { NotifyService } from '../../core/services/notify.service';
import {
  KeyRevealDialogComponent,
  KeyRevealDialogData,
} from '../../shared/components/key-reveal-dialog/key-reveal-dialog.component';
import { toErrorMessage } from '../../shared/helpers/api-error';
import {
  createSubscription,
  createSubscriptionSuccess,
  deleteSubscription,
  deleteSubscriptionSuccess,
  loadApiOptions,
  loadApiOptionsSuccess,
  loadSubscription,
  loadSubscriptionSuccess,
  loadSubscriptions,
  loadSubscriptionsSuccess,
  regenerateKey,
  regenerateKeySuccess,
  setSubscriptionApis,
  setSubscriptionStatus,
  subscriptionChanged,
  subscriptionsFailure,
  updateSubscription,
} from './subscriptions.action';

/** The management API caps page size at 50. */
const API_OPTIONS_PAGE_SIZE = 50;

const STATUS_MESSAGES = {
  Active: 'Subscription activated.',
  Suspended: 'Subscription suspended. Its keys stop working on the next refresh.',
  Revoked: 'Subscription revoked. Its keys are permanently disabled.',
} as const;

@Injectable()
export class SubscriptionsEffects {
  private readonly actions$ = inject(Actions);
  private readonly subscriptionsService = inject(SUBSCRIPTIONS_SERVICE_TOKEN);
  private readonly apisService = inject(APIS_SERVICE_TOKEN);
  private readonly notify = inject(NotifyService);
  private readonly dialog = inject(MatDialog);
  private readonly router = inject(Router);

  readonly loadSubscriptions$ = createEffect(() =>
    this.actions$.pipe(
      ofType(loadSubscriptions),
      switchMap(({ query }) =>
        this.subscriptionsService.list(query).pipe(
          map(page => loadSubscriptionsSuccess({ page })),
          this.fail('Subscriptions could not be loaded.'),
        ),
      ),
    ),
  );

  readonly loadSubscription$ = createEffect(() =>
    this.actions$.pipe(
      ofType(loadSubscription),
      switchMap(({ id }) =>
        this.subscriptionsService.get(id).pipe(
          map(subscription => loadSubscriptionSuccess({ subscription })),
          this.fail('The subscription could not be loaded.'),
        ),
      ),
    ),
  );

  readonly loadApiOptions$ = createEffect(() =>
    this.actions$.pipe(
      ofType(loadApiOptions),
      switchMap(() =>
        this.apisService.list({ page: 1, pageSize: API_OPTIONS_PAGE_SIZE }).pipe(
          map(page => loadApiOptionsSuccess({ apis: page.items })),
          this.fail('APIs could not be loaded.'),
        ),
      ),
    ),
  );

  readonly create$ = createEffect(() =>
    this.actions$.pipe(
      ofType(createSubscription),
      mergeMap(({ request }) =>
        this.subscriptionsService.create(request).pipe(
          tap(created =>
            this.revealKeys({
              title: `Keys for ${created.subscription.name}`,
              keys: [
                { slot: 'Primary', key: created.primaryKey },
                { slot: 'Secondary', key: created.secondaryKey },
              ],
            }),
          ),
          map(created => createSubscriptionSuccess({ subscription: created.subscription })),
          this.fail('The subscription could not be created.'),
        ),
      ),
    ),
  );

  readonly update$ = createEffect(() =>
    this.actions$.pipe(
      ofType(updateSubscription),
      mergeMap(({ id, request }) =>
        this.subscriptionsService.update(id, request).pipe(
          map(subscription => subscriptionChanged({ subscription, message: 'Subscription saved.' })),
          this.fail('The subscription could not be saved.'),
        ),
      ),
    ),
  );

  readonly setApis$ = createEffect(() =>
    this.actions$.pipe(
      ofType(setSubscriptionApis),
      mergeMap(({ id, apiIds }) =>
        this.subscriptionsService.setApis(id, apiIds).pipe(
          map(subscription => subscriptionChanged({ subscription, message: 'API access updated.' })),
          this.fail('API access could not be updated.'),
        ),
      ),
    ),
  );

  readonly setStatus$ = createEffect(() =>
    this.actions$.pipe(
      ofType(setSubscriptionStatus),
      mergeMap(({ id, status }) =>
        this.subscriptionsService.setStatus(id, status).pipe(
          map(subscription => subscriptionChanged({ subscription, message: STATUS_MESSAGES[status] })),
          this.fail('The subscription status could not be changed.'),
        ),
      ),
    ),
  );

  readonly regenerate$ = createEffect(() =>
    this.actions$.pipe(
      ofType(regenerateKey),
      mergeMap(({ id, slot }) =>
        this.subscriptionsService.regenerateKey(id, slot).pipe(
          tap(secret =>
            this.revealKeys({
              title: `New ${secret.slot.toLowerCase()} key`,
              keys: [{ slot: secret.slot, key: secret.key }],
            }),
          ),
          map(() => regenerateKeySuccess({ id, slot })),
          this.fail('The key could not be regenerated.'),
        ),
      ),
    ),
  );

  readonly delete$ = createEffect(() =>
    this.actions$.pipe(
      ofType(deleteSubscription),
      mergeMap(({ id }) =>
        this.subscriptionsService.delete(id).pipe(
          map(() => deleteSubscriptionSuccess({ id })),
          this.fail('The subscription could not be deleted.'),
        ),
      ),
    ),
  );

  /** Key hints and timestamps come from the stored subscription. */
  readonly reloadAfterRegenerate$ = createEffect(() =>
    this.actions$.pipe(
      ofType(regenerateKeySuccess),
      map(({ id }) => loadSubscription({ id })),
    ),
  );

  readonly afterCreate$ = createEffect(
    () =>
      this.actions$.pipe(
        ofType(createSubscriptionSuccess),
        tap(({ subscription }) => void this.router.navigate(['/subscriptions', subscription.id])),
      ),
    { dispatch: false },
  );

  readonly afterChange$ = createEffect(
    () =>
      this.actions$.pipe(
        ofType(subscriptionChanged),
        tap(({ message }) => this.notify.success(message)),
      ),
    { dispatch: false },
  );

  readonly afterDelete$ = createEffect(
    () =>
      this.actions$.pipe(
        ofType(deleteSubscriptionSuccess),
        tap(() => {
          this.notify.success('Subscription deleted.');
          void this.router.navigate(['/subscriptions']);
        }),
      ),
    { dispatch: false },
  );

  private revealKeys(data: KeyRevealDialogData): void {
    this.dialog.open(KeyRevealDialogComponent, { data, disableClose: true, width: '36rem', maxWidth: '95vw' });
  }

  private fail(fallback: string) {
    return (source: Observable<Action>): Observable<Action> =>
      source.pipe(catchError(error => of(subscriptionsFailure({ error: toErrorMessage(error, fallback) }))));
  }
}
