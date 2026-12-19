import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { AppMaterialModule } from '../app-material.module';
import { AuthPolicyBuilderModule } from './components/auth-policy-builder/auth-policy-builder.module';
import { ConfirmDialogModule } from './components/confirm-dialog/confirm-dialog.module';
import { EmptyStateModule } from './components/empty-state/empty-state.module';
import { KeyRevealDialogModule } from './components/key-reveal-dialog/key-reveal-dialog.module';
import { LoaderModule } from './components/loader/loader.module';
import { MetricCardModule } from './components/metric-card/metric-card.module';
import { PageHeaderModule } from './components/page-header/page-header.module';
import { SectionPanelModule } from './components/section-panel/section-panel.module';
import { PipesModule } from './pipes/pipes.module';

const SHARED_COMPONENT_MODULES = [
  AuthPolicyBuilderModule,
  ConfirmDialogModule,
  EmptyStateModule,
  KeyRevealDialogModule,
  LoaderModule,
  MetricCardModule,
  PageHeaderModule,
  PipesModule,
  SectionPanelModule,
];

@NgModule({
  imports: [
    CommonModule,
    FormsModule,
    ReactiveFormsModule,
    RouterModule,
    AppMaterialModule,
    ...SHARED_COMPONENT_MODULES,
  ],
  exports: [
    CommonModule,
    FormsModule,
    ReactiveFormsModule,
    RouterModule,
    AppMaterialModule,
    ...SHARED_COMPONENT_MODULES,
  ],
})
export class SharedModule {}
