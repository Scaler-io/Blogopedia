import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder } from '@angular/forms';
import { MatDialog } from '@angular/material/dialog';
import { ActivatedRoute } from '@angular/router';
import { Store } from '@ngrx/store';
import { map } from 'rxjs';
import { GatewayPermission } from '../../../core/auth/permissions.constants';
import { ApiRequest } from '../../../core/model/api.model';
import { RouteMode } from '../../../core/model/import.model';
import { RouteResponse } from '../../../core/model/route.model';
import { fadeIn } from '../../../shared/animations/admin.animations';
import { confirmAction } from '../../../shared/helpers/confirm';
import { emptyToNull } from '../../../shared/helpers/json';
import {
  clearReimportDiff,
  deleteApi,
  deleteRoute,
  disableApi,
  loadApi,
  loadApiSubscriptions,
  publishApi,
  reimportApi,
  updateApi,
} from '../../../state/apis/apis.action';
import {
  selectApiSubscriptions,
  selectApisError,
  selectApisLoading,
  selectApisSaving,
  selectReimportDiff,
  selectSelectedApi,
} from '../../../state/apis/apis.selector';
import { selectHasPermission } from '../../../state/auth/auth.selector';
import { loadPolicies } from '../../../state/config/config.action';
import { selectPolicies } from '../../../state/config/config.selector';
import { ApiFormDialogComponent, ApiFormDialogData } from '../api-form-dialog/api-form-dialog.component';
import { RouteEditorComponent, RouteEditorData } from '../route-editor/route-editor.component';

@Component({
  selector: 'admin-api-detail',
  standalone: false,
  templateUrl: './api-detail.component.html',
  styleUrl: './api-detail.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  animations: [fadeIn],
})
export class ApiDetailComponent implements OnInit {
  private readonly store = inject(Store);
  private readonly dialog = inject(MatDialog);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly api = this.store.selectSignal(selectSelectedApi);
  protected readonly subscriptions = this.store.selectSignal(selectApiSubscriptions);
  protected readonly reimportDiff = this.store.selectSignal(selectReimportDiff);
  protected readonly policies = this.store.selectSignal(selectPolicies);
  protected readonly isLoading = this.store.selectSignal(selectApisLoading);
  protected readonly isSaving = this.store.selectSignal(selectApisSaving);
  protected readonly error = this.store.selectSignal(selectApisError);
  protected readonly canManage = this.store.selectSignal(selectHasPermission(GatewayPermission.ApiManage));

  protected readonly routeColumns = ['routeId', 'match', 'auth', 'cluster', 'enabled', 'actions'];
  protected readonly enabledRoutes = computed(() => this.api()?.routes.filter(route => route.enabled).length ?? 0);

  protected readonly reimportForm = inject(FormBuilder).nonNullable.group({
    routeMode: ['Operation' as RouteMode],
    pathPrefix: [''],
    defaultAuthPolicy: [null as string | null],
  });

  ngOnInit(): void {
    this.store.dispatch(loadPolicies());
    this.route.paramMap
      .pipe(
        map(params => params.get('id')!),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(id => {
        this.store.dispatch(loadApi({ id }));
        this.store.dispatch(loadApiSubscriptions({ id }));
      });
  }

  protected edit(): void {
    const api = this.api();
    if (!api) {
      return;
    }
    this.dialog
      .open<ApiFormDialogComponent, ApiFormDialogData, ApiRequest>(ApiFormDialogComponent, {
        data: { api },
        width: '40rem',
        maxWidth: '95vw',
      })
      .afterClosed()
      .subscribe(request => {
        if (request) {
          this.store.dispatch(updateApi({ id: api.id, request }));
        }
      });
  }

  protected publish(): void {
    const api = this.api();
    if (!api) {
      return;
    }
    confirmAction(this.dialog, {
      title: `Publish ${api.name}?`,
      message: `Its ${this.enabledRoutes()} enabled routes start serving traffic on the next config refresh.`,
      confirmLabel: 'Publish',
    }).subscribe(() => this.store.dispatch(publishApi({ id: api.id })));
  }

  protected disable(): void {
    const api = this.api();
    if (!api) {
      return;
    }
    confirmAction(this.dialog, {
      title: `Disable ${api.name}?`,
      message: 'Its routes stop serving traffic on the next config refresh. Stored config is kept.',
      confirmLabel: 'Disable',
      danger: true,
    }).subscribe(() => this.store.dispatch(disableApi({ id: api.id })));
  }

  protected remove(): void {
    const api = this.api();
    if (!api) {
      return;
    }
    confirmAction(this.dialog, {
      title: `Delete ${api.name}?`,
      message: 'This deletes the API, its routes, and the clusters it owns. Subscriptions lose access to it.',
      confirmLabel: 'Delete',
      danger: true,
    }).subscribe(() => this.store.dispatch(deleteApi({ id: api.id })));
  }

  protected openRoute(route: RouteResponse | null): void {
    const api = this.api();
    if (!api) {
      return;
    }
    this.dialog.open<RouteEditorComponent, RouteEditorData>(RouteEditorComponent, {
      data: {
        apiId: api.id,
        route,
        clusterIds: api.clusters.map(cluster => cluster.clusterId),
        policies: this.policies(),
      },
      position: { right: '0', top: '0' },
      height: '100vh',
      width: '48rem',
      maxWidth: '100vw',
      panelClass: 'gw-side-sheet',
      autoFocus: 'first-tabbable',
    });
  }

  protected removeRoute(route: RouteResponse): void {
    confirmAction(this.dialog, {
      title: `Delete route ${route.routeId}?`,
      message: 'Published traffic on this route stops on the next config refresh.',
      confirmLabel: 'Delete',
      danger: true,
    }).subscribe(() => this.store.dispatch(deleteRoute({ apiId: route.apiId, id: route.id })));
  }

  protected reimport(apply: boolean): void {
    const api = this.api();
    if (!api) {
      return;
    }
    const value = this.reimportForm.getRawValue();
    this.store.dispatch(
      reimportApi({
        id: api.id,
        request: {
          routeMode: value.routeMode,
          pathPrefix: emptyToNull(value.pathPrefix),
          defaultAuthPolicy: value.defaultAuthPolicy,
          apply,
        },
      }),
    );
  }

  protected clearDiff(): void {
    this.store.dispatch(clearReimportDiff());
  }
}
