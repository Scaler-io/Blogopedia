import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { EffectsModule } from '@ngrx/effects';
import { StoreModule } from '@ngrx/store';
import { ImportApiService } from '../../core/services/api/import-api.service';
import { IMPORT_SERVICE_TOKEN } from '../../core/services/interface/import-service.interface';
import { SharedModule } from '../../shared/shared.module';
import { ImportEffects } from '../../state/import/import.effect';
import { IMPORT_STATE_NAME, importReducer } from '../../state/import/import.reducer';
import { ImportWizardComponent } from './import-wizard/import-wizard.component';

@NgModule({
  declarations: [ImportWizardComponent],
  imports: [
    SharedModule,
    RouterModule.forChild([{ path: '', component: ImportWizardComponent }]),
    StoreModule.forFeature(IMPORT_STATE_NAME, importReducer),
    EffectsModule.forFeature([ImportEffects]),
  ],
  providers: [{ provide: IMPORT_SERVICE_TOKEN, useClass: ImportApiService }],
})
export class ImportModule {}
