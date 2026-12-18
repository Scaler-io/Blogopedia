import { CommonModule } from '@angular/common';
import { NgModule } from '@angular/core';
import { AppMaterialModule } from '../../../app-material.module';
import { SidebarNavLinkModule } from '../sidebar-nav-link/sidebar-nav-link.module';
import { SidebarExpandableNavItemComponent } from './sidebar-expandable-nav-item.component';

@NgModule({
  declarations: [SidebarExpandableNavItemComponent],
  imports: [CommonModule, AppMaterialModule, SidebarNavLinkModule],
  exports: [SidebarExpandableNavItemComponent],
})
export class SidebarExpandableNavItemModule {}
