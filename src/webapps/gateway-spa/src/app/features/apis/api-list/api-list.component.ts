import { ChangeDetectionStrategy, Component, OnInit, inject } from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { PageEvent } from '@angular/material/paginator';
import { ActivatedRoute } from '@angular/router';
import { Store } from '@ngrx/store';
import { GatewayPermission } from '../../../core/auth/permissions.constants';
import { AdminRouteData } from '../../../core/guards/permission-route-data';
import { API_STATUSES, ApiListQuery, ApiRequest, ApiStatus } from '../../../core/model/api.model';
import { fadeIn } from '../../../shared/animations/admin.animations';
import { loadApis, createApi } from '../../../state/apis/apis.action';
import { selectApisError, selectApisLoading, selectApisPage, selectApisQuery } from '../../../state/apis/apis.selector';
import { selectHasPermission } from '../../../state/auth/auth.selector';
import { ApiFormDialogComponent, ApiFormDialogData } from '../api-form-dialog/api-form-dialog.component';

@Component({
  selector: 'admin-api-list',
  standalone: false,
  templateUrl: './api-list.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  animations: [fadeIn],
})
export class ApiListComponent implements OnInit {
  private readonly store = inject(Store);
  private readonly dialog = inject(MatDialog);

  protected readonly page = inject(ActivatedRoute).snapshot.data as AdminRouteData;
  protected readonly statuses = API_STATUSES;
  protected readonly columns = ['name', 'status', 'routes', 'subscription', 'cluster', 'updated'];
  protected readonly query = this.store.selectSignal(selectApisQuery);
  protected readonly result = this.store.selectSignal(selectApisPage);
  protected readonly isLoading = this.store.selectSignal(selectApisLoading);
  protected readonly error = this.store.selectSignal(selectApisError);
  protected readonly canManage = this.store.selectSignal(selectHasPermission(GatewayPermission.ApiManage));

  ngOnInit(): void {
    this.load(this.query());
  }

  protected onSearch(search: string): void {
    this.load({ ...this.query(), page: 1, search: search.trim() || null });
  }

  protected onStatus(status: ApiStatus | null): void {
    this.load({ ...this.query(), page: 1, status });
  }

  protected onPage(event: PageEvent): void {
    this.load({ ...this.query(), page: event.pageIndex + 1, pageSize: event.pageSize });
  }

  protected openCreate(): void {
    this.dialog
      .open<ApiFormDialogComponent, ApiFormDialogData, ApiRequest>(ApiFormDialogComponent, {
        data: { api: null },
        width: '40rem',
        maxWidth: '95vw',
      })
      .afterClosed()
      .subscribe(request => {
        if (request) {
          this.store.dispatch(createApi({ request }));
        }
      });
  }

  private load(query: ApiListQuery): void {
    this.store.dispatch(loadApis({ query }));
  }
}
