import { CommonModule } from '@angular/common';
import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { AppMaterialModule } from '../../app-material.module';
import { SidebarExpandableNavItemModule } from './sidebar-expandable-nav-item/sidebar-expandable-nav-item.module';
import { SidebarNavLinkModule } from './sidebar-nav-link/sidebar-nav-link.module';
import { SidebarComponent } from './sidebar.component';

@NgModule({
  declarations: [SidebarComponent],
  imports: [CommonModule, RouterModule, AppMaterialModule, SidebarNavLinkModule, SidebarExpandableNavItemModule],
  exports: [SidebarComponent],
})
export class SidebarModule {}
