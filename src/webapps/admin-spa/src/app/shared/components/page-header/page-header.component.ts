import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/**
 * Page title row: icon tile, title, subtitle, and `[page-actions]` on the right.
 * Each routed screen renders its own header, usually from route `data`.
 */
@Component({
  selector: 'admin-page-header',
  standalone: false,
  templateUrl: './page-header.component.html',
  styleUrl: './page-header.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PageHeaderComponent {
  readonly heading = input.required<string>();
  readonly description = input<string>();
  readonly icon = input<string>();
}
