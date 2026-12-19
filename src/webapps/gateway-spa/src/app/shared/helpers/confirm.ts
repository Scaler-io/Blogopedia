import { MatDialog } from '@angular/material/dialog';
import { Observable, filter, map } from 'rxjs';
import { ConfirmDialogComponent, ConfirmDialogData } from '../components/confirm-dialog/confirm-dialog.component';

/** Emits once when the user confirms; completes silently on cancel. */
export function confirmAction(dialog: MatDialog, data: ConfirmDialogData): Observable<void> {
  return dialog
    .open<ConfirmDialogComponent, ConfirmDialogData, boolean>(ConfirmDialogComponent, { data, width: '28rem', maxWidth: '95vw' })
    .afterClosed()
    .pipe(
      filter(confirmed => confirmed === true),
      map(() => undefined),
    );
}
