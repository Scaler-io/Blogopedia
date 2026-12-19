import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Centered icon, title, and message for screens without content yet. Default slot holds actions. */
@Component({
  selector: 'admin-empty-state',
  standalone: false,
  templateUrl: './empty-state.component.html',
  styleUrl: './empty-state.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EmptyStateComponent {
  /** `bp:*` icon name. */
  readonly icon = input('clock');
  readonly heading = input.required<string>();
  readonly message = input<string>();
}
