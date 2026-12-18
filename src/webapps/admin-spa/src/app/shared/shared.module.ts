import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { AppMaterialModule } from '../app-material.module';
import { BarChartModule } from './components/bar-chart/bar-chart.module';
import { EmptyStateModule } from './components/empty-state/empty-state.module';
import { LoaderModule } from './components/loader/loader.module';
import { MetricCardModule } from './components/metric-card/metric-card.module';
import { PageHeaderModule } from './components/page-header/page-header.module';
import { SectionPanelModule } from './components/section-panel/section-panel.module';

const SHARED_COMPONENT_MODULES = [
  BarChartModule,
  EmptyStateModule,
  LoaderModule,
  MetricCardModule,
  PageHeaderModule,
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
