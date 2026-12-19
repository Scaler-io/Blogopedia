import { CommonModule } from '@angular/common';
import { NgModule } from '@angular/core';
import { AppMaterialModule } from '../../../app-material.module';
import { MetricCardComponent } from './metric-card.component';

@NgModule({
  declarations: [MetricCardComponent],
  imports: [CommonModule, AppMaterialModule],
  exports: [MetricCardComponent],
})
export class MetricCardModule {}
