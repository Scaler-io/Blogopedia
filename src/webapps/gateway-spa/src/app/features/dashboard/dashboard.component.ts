import { ChangeDetectionStrategy, Component, OnInit, computed, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { Store } from '@ngrx/store';
import { GatewayPermission } from '../../core/auth/permissions.constants';
import { AdminRouteData } from '../../core/guards/permission-route-data';
import { MetricTone } from '../../core/model/common.model';
import { fadeIn, staggerIn } from '../../shared/animations/admin.animations';
import { selectHasPermission } from '../../state/auth/auth.selector';
import { loadConfigStatus } from '../../state/config/config.action';
import { selectConfigError, selectConfigLoading, selectConfigStatus } from '../../state/config/config.selector';

interface DashboardMetric {
  id: string;
  label: string;
  value: string;
  icon: string;
  tone: MetricTone;
  hint: string;
}

@Component({
  selector: 'admin-dashboard',
  standalone: false,
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  animations: [fadeIn, staggerIn],
})
export class DashboardComponent implements OnInit {
  private readonly store = inject(Store);

  protected readonly page = inject(ActivatedRoute).snapshot.data as AdminRouteData;
  protected readonly status = this.store.selectSignal(selectConfigStatus);
  protected readonly isLoading = this.store.selectSignal(selectConfigLoading);
  protected readonly error = this.store.selectSignal(selectConfigError);
  protected readonly canImport = this.store.selectSignal(selectHasPermission(GatewayPermission.ApiManage));

  protected readonly metrics = computed<DashboardMetric[]>(() => {
    const status = this.status();
    if (!status) {
      return [];
    }
    return [
      {
        id: 'version',
        label: 'Config version',
        value: `${status.loadedVersion ?? '–'} / ${status.storedVersion}`,
        icon: 'refresh',
        tone: status.inSync ? 'accent' : 'warn',
        hint: status.inSync ? 'Live matches stored' : 'Live is behind stored',
      },
      {
        id: 'apis',
        label: 'APIs',
        value: `${status.apiCount}`,
        icon: 'apis',
        tone: 'info',
        hint: 'Onboarded, any status',
      },
      {
        id: 'routes',
        label: 'Routes',
        value: `${status.liveRouteCount} / ${status.routeCount}`,
        icon: 'route',
        tone: 'accent',
        hint: 'Live of stored',
      },
      {
        id: 'subscriptions',
        label: 'Subscriptions',
        value: `${status.subscriptionCount}`,
        icon: 'key',
        tone: 'info',
        hint: `${status.liveClusterCount} of ${status.clusterCount} clusters live`,
      },
    ];
  });

  ngOnInit(): void {
    this.refresh();
  }

  protected refresh(): void {
    this.store.dispatch(loadConfigStatus());
  }
}
