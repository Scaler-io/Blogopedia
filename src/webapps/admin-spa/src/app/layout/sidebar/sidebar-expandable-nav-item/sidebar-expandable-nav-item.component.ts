import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { expandCollapse } from '../../../shared/animations/admin.animations';
import { NavItem } from '../../../core/model/navigation.model';

/** Sidebar group with a toggle header and a list of child links. */
@Component({
  selector: 'admin-sidebar-expandable-nav-item',
  standalone: false,
  templateUrl: './sidebar-expandable-nav-item.component.html',
  styleUrl: './sidebar-expandable-nav-item.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  animations: [expandCollapse],
})
export class SidebarExpandableNavItemComponent {
  readonly item = input.required<NavItem>();
  readonly expanded = input(false);
  readonly collapsed = input(false);
  readonly toggle = output<void>();
  readonly navigate = output<void>();
}
