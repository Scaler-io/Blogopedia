import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Full-area spinner overlay. Hidden unless `enabled` is true. */
@Component({
  selector: 'admin-loader',
  standalone: false,
  templateUrl: './loader.component.html',
  styleUrl: './loader.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LoaderComponent {
  readonly enabled = input(false);
  readonly label = input('Loading');
}
