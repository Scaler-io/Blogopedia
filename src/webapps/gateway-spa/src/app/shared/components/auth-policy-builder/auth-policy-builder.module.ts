import { NgModule } from '@angular/core';
import { AppMaterialModule } from '../../../app-material.module';
import { AuthPolicyBuilderComponent } from './auth-policy-builder.component';

@NgModule({
  declarations: [AuthPolicyBuilderComponent],
  imports: [AppMaterialModule],
  exports: [AuthPolicyBuilderComponent],
})
export class AuthPolicyBuilderModule {}
