import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { MAT_DIALOG_DATA } from '@angular/material/dialog';
import { SubscriptionKeySlot } from '../../../core/model/subscription.model';

export interface KeyRevealDialogData {
  title: string;
  keys: { slot: SubscriptionKeySlot; key: string }[];
}

/**
 * Shows subscription keys exactly once. Gateway stores only their hashes,
 * so closing the dialog is the last chance to copy them.
 */
@Component({
  selector: 'admin-key-reveal-dialog',
  standalone: false,
  templateUrl: './key-reveal-dialog.component.html',
  styleUrl: './key-reveal-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class KeyRevealDialogComponent {
  protected readonly data = inject<KeyRevealDialogData>(MAT_DIALOG_DATA);
  protected readonly single = this.data.keys.length === 1;
  protected readonly copiedSlot = signal<SubscriptionKeySlot | null>(null);
  protected readonly confirmed = signal(false);

  protected onCopied(slot: SubscriptionKeySlot, copied: boolean): void {
    this.copiedSlot.set(copied ? slot : null);
  }
}
