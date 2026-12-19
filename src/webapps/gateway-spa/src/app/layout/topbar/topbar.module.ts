import { CommonModule } from '@angular/common';
import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { AppMaterialModule } from '../../app-material.module';
import { TopbarComponent } from './topbar.component';

@NgModule({
  declarations: [TopbarComponent],
  imports: [CommonModule, RouterModule, AppMaterialModule],
  exports: [TopbarComponent],
})
export class TopbarModule {}
