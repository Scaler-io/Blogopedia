import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

/** One router link in the sidebar. Shows only the icon (with a tooltip) when the rail is collapsed. */
@Component({
  selector: 'admin-sidebar-nav-link',
  standalone: false,
  templateUrl: './sidebar-nav-link.component.html',
  styleUrl: './sidebar-nav-link.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SidebarNavLinkComponent {
  readonly link = input.required<string>();
  readonly icon = input.required<string>();
  readonly label = input.required<string>();
  readonly collapsed = input(false);
  readonly nested = input(false);
  readonly navigate = output<void>();
}
