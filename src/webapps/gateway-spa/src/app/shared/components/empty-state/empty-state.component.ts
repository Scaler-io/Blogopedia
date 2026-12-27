import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Centered illustration or icon, title, and message for screens without content yet. Default slot holds actions. */
@Component({
  selector: 'admin-empty-state',
  standalone: false,
  templateUrl: './empty-state.component.html',
  styleUrl: './empty-state.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EmptyStateComponent {
  /** `bp:*` icon name, used when no illustration is set. */
  readonly icon = input('clock');
  /** File name under `assets/images/illustrations`, without `.svg`. */
  readonly illustration = input<string>();
  readonly heading = input.required<string>();
  readonly message = input<string>();
}
