import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, effect, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { MatDialog } from '@angular/material/dialog';
import { ActivatedRoute } from '@angular/router';
import { Store } from '@ngrx/store';
import { map } from 'rxjs';
import { GatewayPermission } from '../../../core/auth/permissions.constants';
import { SubscriptionKeySlot, SubscriptionRequest, SubscriptionStatus } from '../../../core/model/subscription.model';
import { fadeIn } from '../../../shared/animations/admin.animations';
import { confirmAction } from '../../../shared/helpers/confirm';
import { selectHasPermission } from '../../../state/auth/auth.selector';
import {
  clearSubscriptionsError,
  deleteSubscription,
  loadApiOptions,
  loadSubscription,
  regenerateKey,
  setSubscriptionApis,
  setSubscriptionStatus,
  updateSubscription,
} from '../../../state/subscriptions/subscriptions.action';
import {
  selectApiOptions,
  selectSelectedSubscription,
  selectSubscriptionsError,
  selectSubscriptionsLoading,
  selectSubscriptionsSaving,
} from '../../../state/subscriptions/subscriptions.selector';
import {
  SubscriptionFormDialogComponent,
  SubscriptionFormDialogData,
} from '../subscription-form-dialog/subscription-form-dialog.component';

const STATUS_CONFIRM: Record<SubscriptionStatus, { title: string; message: string; label: string; danger: boolean }> = {
  Active: { title: 'Activate', message: 'Its keys work again on the next config refresh.', label: 'Activate', danger: false },
  Suspended: {
    title: 'Suspend',
    message: 'Its keys stop working on the next config refresh. You can activate it again later.',
    label: 'Suspend',
    danger: true,
  },
  Revoked: {
    title: 'Revoke',
    message: 'Its keys stop working for good. A revoked subscription cannot be activated again.',
    label: 'Revoke',
    danger: true,
  },
};

@Component({
  selector: 'admin-subscription-detail',
  standalone: false,
  templateUrl: './subscription-detail.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  animations: [fadeIn],
})
export class SubscriptionDetailComponent implements OnInit {
  private readonly store = inject(Store);
  private readonly dialog = inject(MatDialog);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly subscription = this.store.selectSignal(selectSelectedSubscription);
  protected readonly apiOptions = this.store.selectSignal(selectApiOptions);
  protected readonly isLoading = this.store.selectSignal(selectSubscriptionsLoading);
  protected readonly isSaving = this.store.selectSignal(selectSubscriptionsSaving);
  protected readonly error = this.store.selectSignal(selectSubscriptionsError);
  protected readonly canManage = this.store.selectSignal(selectHasPermission(GatewayPermission.SubscriptionManage));
  protected readonly keyColumns = ['slot', 'hint', 'created', 'actions'];

  protected readonly apiAccess = new FormControl<string[]>([], { nonNullable: true });

  constructor() {
    effect(() => {
      const subscription = this.subscription();
      this.apiAccess.setValue(subscription?.apis.map(api => api.apiId) ?? []);
      this.apiAccess.markAsPristine();
      if (!this.canManage() || subscription?.status === 'Revoked') {
        this.apiAccess.disable();
      } else {
        this.apiAccess.enable();
      }
    });
  }

  ngOnInit(): void {
    this.store.dispatch(clearSubscriptionsError());
    if (this.canManage()) {
      this.store.dispatch(loadApiOptions());
    }
    this.route.paramMap
      .pipe(
        map(params => params.get('id')!),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(id => this.store.dispatch(loadSubscription({ id })));
  }

  protected edit(): void {
    const subscription = this.subscription();
    if (!subscription) {
      return;
    }
    this.dialog
      .open<SubscriptionFormDialogComponent, SubscriptionFormDialogData, SubscriptionRequest>(SubscriptionFormDialogComponent, {
        data: { subscription, apis: this.apiOptions() },
        width: '40rem',
        maxWidth: '95vw',
      })
      .afterClosed()
      .subscribe(request => {
        if (request) {
          this.store.dispatch(updateSubscription({ id: subscription.id, request }));
        }
      });
  }

  protected saveApis(): void {
    const subscription = this.subscription();
    if (subscription) {
      this.store.dispatch(setSubscriptionApis({ id: subscription.id, apiIds: this.apiAccess.value }));
    }
  }

  protected setStatus(status: SubscriptionStatus): void {
    const subscription = this.subscription();
    if (!subscription) {
      return;
    }
    const copy = STATUS_CONFIRM[status];
    confirmAction(this.dialog, {
      title: `${copy.title} ${subscription.name}?`,
      message: copy.message,
      confirmLabel: copy.label,
      danger: copy.danger,
    }).subscribe(() => this.store.dispatch(setSubscriptionStatus({ id: subscription.id, status })));
  }

  protected regenerate(slot: SubscriptionKeySlot): void {
    const subscription = this.subscription();
    if (!subscription) {
      return;
    }
    confirmAction(this.dialog, {
      title: `Regenerate the ${slot.toLowerCase()} key?`,
      message: `The current ${slot.toLowerCase()} key stops working on the next config refresh. Move callers to the other key first.`,
      confirmLabel: 'Regenerate',
      danger: true,
    }).subscribe(() => this.store.dispatch(regenerateKey({ id: subscription.id, slot })));
  }

  protected remove(): void {
    const subscription = this.subscription();
    if (!subscription) {
      return;
    }
    confirmAction(this.dialog, {
      title: `Delete ${subscription.name}?`,
      message: 'Its keys stop working on the next config refresh and the record is removed.',
      confirmLabel: 'Delete',
      danger: true,
    }).subscribe(() => this.store.dispatch(deleteSubscription({ id: subscription.id })));
  }
}
