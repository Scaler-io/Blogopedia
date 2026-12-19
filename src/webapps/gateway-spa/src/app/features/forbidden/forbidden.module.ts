import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { SharedModule } from '../../shared/shared.module';
import { ForbiddenComponent } from './forbidden.component';

@NgModule({
  declarations: [ForbiddenComponent],
  imports: [SharedModule, RouterModule.forChild([{ path: '', component: ForbiddenComponent }])],
})
export class ForbiddenModule {}
