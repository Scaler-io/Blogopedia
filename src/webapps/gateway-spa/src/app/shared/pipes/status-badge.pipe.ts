import { Pipe, PipeTransform } from '@angular/core';

const STATUS_BADGES: Readonly<Record<string, string>> = {
  Published: 'bp-badge bp-badge--success',
  Active: 'bp-badge bp-badge--success',
  Draft: 'bp-badge bp-badge--info',
  Suspended: 'bp-badge bp-badge--info',
  Disabled: 'bp-badge bp-badge--warn',
  Revoked: 'bp-badge bp-badge--warn',
};

/** Badge classes for API and subscription statuses: `<span [class]="status | statusBadge">`. */
@Pipe({ name: 'statusBadge', standalone: false })
export class StatusBadgePipe implements PipeTransform {
  transform(status: string | null | undefined): string {
    return (status && STATUS_BADGES[status]) || 'bp-badge';
  }
}
