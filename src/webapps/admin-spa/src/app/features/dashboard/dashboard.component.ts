import { ChangeDetectionStrategy, Component, OnInit, computed, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { Store } from '@ngrx/store';
import { AdminRouteData } from '../../core/guards/permission-route-data';
import { fadeIn, staggerIn } from '../../shared/animations/admin.animations';
import { loadDashboard } from '../../state/dashboard/dashboard.action';
import {
  selectDashboardError,
  selectDashboardLoading,
  selectDashboardSummary,
} from '../../state/dashboard/dashboard.selector';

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
  protected readonly summary = this.store.selectSignal(selectDashboardSummary);
  protected readonly isLoading = this.store.selectSignal(selectDashboardLoading);
  protected readonly error = this.store.selectSignal(selectDashboardError);
  protected readonly weeklyTotal = computed(() =>
    (this.summary()?.weeklyPublishing ?? []).reduce((total, day) => total + day.value, 0),
  );

  ngOnInit(): void {
    this.store.dispatch(loadDashboard());
  }
}
