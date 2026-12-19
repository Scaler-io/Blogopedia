import { NgModule } from '@angular/core';
import { AppMaterialModule } from '../../../app-material.module';
import { ConfirmDialogComponent } from './confirm-dialog.component';

@NgModule({
  declarations: [ConfirmDialogComponent],
  imports: [AppMaterialModule],
  exports: [ConfirmDialogComponent],
})
export class ConfirmDialogModule {}
