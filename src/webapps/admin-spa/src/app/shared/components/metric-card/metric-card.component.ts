import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { MetricTone } from '../../../core/model/dashboard.model';

/** Headline KPI card: label, tinted icon tile, large value, change pill, and hint. */
@Component({
  selector: 'admin-metric-card',
  standalone: false,
  templateUrl: './metric-card.component.html',
  styleUrl: './metric-card.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MetricCardComponent {
  readonly label = input.required<string>();
  readonly value = input.required<string>();
  /** `bp:*` icon name. */
  readonly icon = input<string>();
  readonly delta = input<string>();
  readonly tone = input<MetricTone>('accent');
  readonly hint = input<string>();
}
