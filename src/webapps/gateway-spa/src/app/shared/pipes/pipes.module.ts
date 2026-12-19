import { NgModule } from '@angular/core';
import { StatusBadgePipe } from './status-badge.pipe';

@NgModule({
  declarations: [StatusBadgePipe],
  exports: [StatusBadgePipe],
})
export class PipesModule {}
