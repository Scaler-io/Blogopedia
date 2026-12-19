import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { Store } from '@ngrx/store';
import { AdminRouteData } from '../../../core/guards/permission-route-data';
import { LiveClusterConfig } from '../../../core/model/config.model';
import { fadeIn } from '../../../shared/animations/admin.animations';
import { formatJson } from '../../../shared/helpers/json';
import { loadConfigStatus, loadEffectiveConfig } from '../../../state/config/config.action';
import {
  selectConfigError,
  selectConfigLoading,
  selectConfigStatus,
  selectEffectiveConfig,
} from '../../../state/config/config.selector';

const API_ID_KEY = 'blogopedia.apiId';
const SUBSCRIPTION_KEY = 'blogopedia.subscriptionRequired';

/** What this Gateway instance serves right now, next to the stored version. */
@Component({
  selector: 'admin-live-config',
  standalone: false,
  templateUrl: './live-config.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  animations: [fadeIn],
})
export class LiveConfigComponent implements OnInit {
  private readonly store = inject(Store);

  protected readonly page = inject(ActivatedRoute).snapshot.data as AdminRouteData;
  protected readonly effective = this.store.selectSignal(selectEffectiveConfig);
  protected readonly status = this.store.selectSignal(selectConfigStatus);
  protected readonly isLoading = this.store.selectSignal(selectConfigLoading);
  protected readonly error = this.store.selectSignal(selectConfigError);
  protected readonly showJson = signal(false);
  protected readonly routeColumns = ['routeId', 'match', 'auth', 'cluster', 'subscription'];
  protected readonly clusterColumns = ['clusterId', 'loadBalancing', 'destinations'];

  protected readonly json = computed(() => formatJson(this.effective()));
  protected readonly apiIdKey = API_ID_KEY;
  protected readonly subscriptionKey = SUBSCRIPTION_KEY;

  ngOnInit(): void {
    this.refresh();
  }

  protected refresh(): void {
    this.store.dispatch(loadEffectiveConfig());
    this.store.dispatch(loadConfigStatus());
  }

  protected destinations(cluster: LiveClusterConfig): string {
    return Object.entries(cluster.destinations ?? {})
      .map(([name, destination]) => `${name}: ${destination.address}`)
      .join(', ');
  }
}
