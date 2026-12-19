import { ChangeDetectionStrategy, Component, OnInit, inject } from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { PageEvent } from '@angular/material/paginator';
import { ActivatedRoute } from '@angular/router';
import { Store } from '@ngrx/store';
import { GatewayPermission } from '../../../core/auth/permissions.constants';
import { AdminRouteData } from '../../../core/guards/permission-route-data';
import {
  SUBSCRIPTION_STATUSES,
  SubscriptionListQuery,
  SubscriptionRequest,
  SubscriptionStatus,
} from '../../../core/model/subscription.model';
import { fadeIn } from '../../../shared/animations/admin.animations';
import { selectHasPermission } from '../../../state/auth/auth.selector';
import { createSubscription, loadApiOptions, loadSubscriptions } from '../../../state/subscriptions/subscriptions.action';
import {
  selectApiOptions,
  selectSubscriptionsError,
  selectSubscriptionsLoading,
  selectSubscriptionsPage,
  selectSubscriptionsQuery,
} from '../../../state/subscriptions/subscriptions.selector';
import {
  SubscriptionFormDialogComponent,
  SubscriptionFormDialogData,
} from '../subscription-form-dialog/subscription-form-dialog.component';

@Component({
  selector: 'admin-subscription-list',
  standalone: false,
  templateUrl: './subscription-list.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  animations: [fadeIn],
})
export class SubscriptionListComponent implements OnInit {
  private readonly store = inject(Store);
  private readonly dialog = inject(MatDialog);

  protected readonly page = inject(ActivatedRoute).snapshot.data as AdminRouteData;
  protected readonly statuses = SUBSCRIPTION_STATUSES;
  protected readonly columns = ['name', 'status', 'apis', 'expires', 'updated'];
  protected readonly query = this.store.selectSignal(selectSubscriptionsQuery);
  protected readonly result = this.store.selectSignal(selectSubscriptionsPage);
  protected readonly apiOptions = this.store.selectSignal(selectApiOptions);
  protected readonly isLoading = this.store.selectSignal(selectSubscriptionsLoading);
  protected readonly error = this.store.selectSignal(selectSubscriptionsError);
  protected readonly canManage = this.store.selectSignal(selectHasPermission(GatewayPermission.SubscriptionManage));

  ngOnInit(): void {
    this.load(this.query());
    if (this.canManage()) {
      this.store.dispatch(loadApiOptions());
    }
  }

  protected onSearch(search: string): void {
    this.load({ ...this.query(), page: 1, search: search.trim() || null });
  }

  protected onStatus(status: SubscriptionStatus | null): void {
    this.load({ ...this.query(), page: 1, status });
  }

  protected onPage(event: PageEvent): void {
    this.load({ ...this.query(), page: event.pageIndex + 1, pageSize: event.pageSize });
  }

  protected openCreate(): void {
    this.dialog
      .open<SubscriptionFormDialogComponent, SubscriptionFormDialogData, SubscriptionRequest>(SubscriptionFormDialogComponent, {
        data: { subscription: null, apis: this.apiOptions() },
        width: '40rem',
        maxWidth: '95vw',
      })
      .afterClosed()
      .subscribe(request => {
        if (request) {
          this.store.dispatch(createSubscription({ request }));
        }
      });
  }

  private load(query: SubscriptionListQuery): void {
    this.store.dispatch(loadSubscriptions({ query }));
  }
}
