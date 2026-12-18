import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { SharedModule } from '../../shared/shared.module';
import { ComingSoonComponent } from './coming-soon.component';

@NgModule({
  declarations: [ComingSoonComponent],
  imports: [SharedModule, RouterModule.forChild([{ path: '', component: ComingSoonComponent }])],
})
export class ComingSoonModule {}
