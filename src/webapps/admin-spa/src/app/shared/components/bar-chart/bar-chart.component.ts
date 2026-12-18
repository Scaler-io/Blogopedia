import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { ChartBar } from '../../../core/model/chart.model';

const VIEW_WIDTH = 280;
const PLOT_TOP = 8;
const BASELINE = 92;
const LABEL_Y = 110;
const BAR_RATIO = 0.58;

interface BarGeometry {
  label: string;
  value: number;
  highlight: boolean;
  x: number;
  y: number;
  width: number;
  height: number;
  center: number;
}

/** Minimal SVG column chart: soft accent bars, highlighted bars in the solid accent. */
@Component({
  selector: 'admin-bar-chart',
  standalone: false,
  templateUrl: './bar-chart.component.html',
  styleUrl: './bar-chart.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BarChartComponent {
  readonly bars = input.required<readonly ChartBar[]>();
  readonly ariaLabel = input.required<string>();

  protected readonly viewBox = `0 0 ${VIEW_WIDTH} 120`;
  protected readonly baseline = BASELINE;
  protected readonly labelY = LABEL_Y;
  protected readonly width = VIEW_WIDTH;

  protected readonly geometry = computed<BarGeometry[]>(() => {
    const bars = this.bars();
    const max = Math.max(1, ...bars.map(bar => bar.value));
    const slot = VIEW_WIDTH / Math.max(1, bars.length);
    const width = slot * BAR_RATIO;

    return bars.map((bar, index) => {
      const height = ((BASELINE - PLOT_TOP) * bar.value) / max;
      const center = slot * index + slot / 2;
      return {
        label: bar.label,
        value: bar.value,
        highlight: !!bar.highlight,
        x: center - width / 2,
        y: BASELINE - height,
        width,
        height,
        center,
      };
    });
  });
}
