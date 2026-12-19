import { NgModule } from '@angular/core';
import { AppMaterialModule } from '../../../app-material.module';
import { KeyRevealDialogComponent } from './key-reveal-dialog.component';

@NgModule({
  declarations: [KeyRevealDialogComponent],
  imports: [AppMaterialModule],
  exports: [KeyRevealDialogComponent],
})
export class KeyRevealDialogModule {}
