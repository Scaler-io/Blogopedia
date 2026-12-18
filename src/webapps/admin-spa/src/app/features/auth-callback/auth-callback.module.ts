import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { SharedModule } from '../../shared/shared.module';
import { AuthCallbackComponent } from './auth-callback.component';

@NgModule({
  declarations: [AuthCallbackComponent],
  imports: [SharedModule, RouterModule.forChild([{ path: '', component: AuthCallbackComponent }])],
})
export class AuthCallbackModule {}
