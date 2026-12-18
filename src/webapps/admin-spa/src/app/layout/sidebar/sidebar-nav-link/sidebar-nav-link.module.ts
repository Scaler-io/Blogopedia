import { CommonModule } from '@angular/common';
import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { AppMaterialModule } from '../../../app-material.module';
import { SidebarNavLinkComponent } from './sidebar-nav-link.component';

@NgModule({
  declarations: [SidebarNavLinkComponent],
  imports: [CommonModule, RouterModule, AppMaterialModule],
  exports: [SidebarNavLinkComponent],
})
export class SidebarNavLinkModule {}
