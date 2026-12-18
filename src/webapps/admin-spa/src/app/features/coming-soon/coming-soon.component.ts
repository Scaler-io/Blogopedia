import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { AdminRouteData } from '../../core/guards/permission-route-data';

/** Placeholder for menu screens that are not built yet. Title and icon come from route data. */
@Component({
  selector: 'admin-coming-soon',
  standalone: false,
  templateUrl: './coming-soon.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ComingSoonComponent {
  protected readonly page = inject(ActivatedRoute).snapshot.data as AdminRouteData;
}
