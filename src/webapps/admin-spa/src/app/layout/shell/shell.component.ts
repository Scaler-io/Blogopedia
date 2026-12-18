import { ChangeDetectionStrategy, Component } from '@angular/core';

/** Authenticated chrome: sidebar, topbar, and the routed screen. Screens render their own page header. */
@Component({
  selector: 'admin-shell',
  standalone: false,
  templateUrl: './shell.component.html',
  styleUrl: './shell.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ShellComponent {}
