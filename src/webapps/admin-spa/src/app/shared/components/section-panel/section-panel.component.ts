import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/**
 * Titled hairline panel for a dashboard section.
 * Slots: default content (body), `[panel-actions]` in the header row.
 */
@Component({
  selector: 'admin-section-panel',
  standalone: false,
  templateUrl: './section-panel.component.html',
  styleUrl: './section-panel.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SectionPanelComponent {
  readonly heading = input.required<string>();
  readonly description = input<string>();
}
