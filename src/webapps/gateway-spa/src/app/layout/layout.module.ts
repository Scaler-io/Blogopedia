import { CommonModule } from '@angular/common';
import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { ShellComponent } from './shell/shell.component';
import { SidebarModule } from './sidebar/sidebar.module';
import { TopbarModule } from './topbar/topbar.module';

@NgModule({
  declarations: [ShellComponent],
  imports: [CommonModule, RouterModule, SidebarModule, TopbarModule],
  exports: [ShellComponent],
})
export class LayoutModule {}
