import { ChangeDetectionStrategy, Component, OnInit, inject } from '@angular/core';
import { PageEvent } from '@angular/material/paginator';
import { ActivatedRoute } from '@angular/router';
import { Store } from '@ngrx/store';
import { GatewayPermission } from '../../../core/auth/permissions.constants';
import { AdminRouteData } from '../../../core/guards/permission-route-data';
import { PageQuery } from '../../../core/model/common.model';
import { fadeIn } from '../../../shared/animations/admin.animations';
import { selectHasPermission } from '../../../state/auth/auth.selector';
import { loadClusters } from '../../../state/clusters/clusters.action';
import {
  selectClustersError,
  selectClustersLoading,
  selectClustersPage,
  selectClustersQuery,
} from '../../../state/clusters/clusters.selector';

@Component({
  selector: 'admin-cluster-list',
  standalone: false,
  templateUrl: './cluster-list.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  animations: [fadeIn],
})
export class ClusterListComponent implements OnInit {
  private readonly store = inject(Store);

  protected readonly page = inject(ActivatedRoute).snapshot.data as AdminRouteData;
  protected readonly columns = ['clusterId', 'loadBalancing', 'destinations', 'routes', 'updated'];
  protected readonly query = this.store.selectSignal(selectClustersQuery);
  protected readonly result = this.store.selectSignal(selectClustersPage);
  protected readonly isLoading = this.store.selectSignal(selectClustersLoading);
  protected readonly error = this.store.selectSignal(selectClustersError);
  protected readonly canManage = this.store.selectSignal(selectHasPermission(GatewayPermission.ApiManage));

  ngOnInit(): void {
    this.load(this.query());
  }

  protected onSearch(search: string): void {
    this.load({ ...this.query(), page: 1, search: search.trim() || undefined });
  }

  protected onPage(event: PageEvent): void {
    this.load({ ...this.query(), page: event.pageIndex + 1, pageSize: event.pageSize });
  }

  private load(query: PageQuery): void {
    this.store.dispatch(loadClusters({ query }));
  }
}
