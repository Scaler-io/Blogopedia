import { Injectable, inject } from '@angular/core';
import { Router } from '@angular/router';
import { Actions, createEffect, ofType } from '@ngrx/effects';
import { Action } from '@ngrx/store';
import { Observable, catchError, map, mergeMap, of, switchMap, tap } from 'rxjs';
import { CLUSTERS_SERVICE_TOKEN } from '../../core/services/interface/clusters-service.interface';
import { NotifyService } from '../../core/services/notify.service';
import { toErrorMessage } from '../../shared/helpers/api-error';
import {
  clustersFailure,
  deleteCluster,
  deleteClusterSuccess,
  loadCluster,
  loadClusterSuccess,
  loadClusters,
  loadClustersSuccess,
  saveCluster,
  saveClusterSuccess,
} from './clusters.action';

@Injectable()
export class ClustersEffects {
  private readonly actions$ = inject(Actions);
  private readonly clustersService = inject(CLUSTERS_SERVICE_TOKEN);
  private readonly notify = inject(NotifyService);
  private readonly router = inject(Router);

  readonly loadClusters$ = createEffect(() =>
    this.actions$.pipe(
      ofType(loadClusters),
      switchMap(({ query }) =>
        this.clustersService.list(query).pipe(
          map(page => loadClustersSuccess({ page })),
          this.fail('Clusters could not be loaded.'),
        ),
      ),
    ),
  );

  readonly loadCluster$ = createEffect(() =>
    this.actions$.pipe(
      ofType(loadCluster),
      switchMap(({ id }) =>
        this.clustersService.get(id).pipe(
          map(cluster => loadClusterSuccess({ cluster })),
          this.fail('The cluster could not be loaded.'),
        ),
      ),
    ),
  );

  readonly saveCluster$ = createEffect(() =>
    this.actions$.pipe(
      ofType(saveCluster),
      mergeMap(({ id, request }) =>
        (id ? this.clustersService.update(id, request) : this.clustersService.create(request)).pipe(
          map(cluster => saveClusterSuccess({ cluster, created: !id })),
          this.fail('The cluster could not be saved.'),
        ),
      ),
    ),
  );

  readonly deleteCluster$ = createEffect(() =>
    this.actions$.pipe(
      ofType(deleteCluster),
      mergeMap(({ id }) =>
        this.clustersService.delete(id).pipe(
          map(() => deleteClusterSuccess({ id })),
          this.fail('The cluster could not be deleted.'),
        ),
      ),
    ),
  );

  readonly afterSave$ = createEffect(
    () =>
      this.actions$.pipe(
        ofType(saveClusterSuccess),
        tap(({ cluster, created }) => {
          this.notify.success(`Cluster ${cluster.clusterId} saved.`);
          if (created) {
            void this.router.navigate(['/clusters', cluster.id], { replaceUrl: true });
          }
        }),
      ),
    { dispatch: false },
  );

  readonly afterDelete$ = createEffect(
    () =>
      this.actions$.pipe(
        ofType(deleteClusterSuccess),
        tap(() => {
          this.notify.success('Cluster deleted.');
          void this.router.navigate(['/clusters']);
        }),
      ),
    { dispatch: false },
  );

  private fail(fallback: string) {
    return (source: Observable<Action>): Observable<Action> =>
      source.pipe(catchError(error => of(clustersFailure({ error: toErrorMessage(error, fallback) }))));
  }
}
