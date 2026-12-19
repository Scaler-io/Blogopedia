import { InjectionToken } from '@angular/core';
import { Observable } from 'rxjs';
import {
  ConfigStatus,
  ConfigValidationRequest,
  ConfigValidationResult,
  EffectiveConfig,
  PolicyCatalog,
} from '../../model/config.model';

export interface IConfigService {
  getStatus(): Observable<ConfigStatus>;
  getEffective(): Observable<EffectiveConfig>;
  validate(request: ConfigValidationRequest): Observable<ConfigValidationResult>;
  getPolicies(): Observable<PolicyCatalog>;
}

export const CONFIG_SERVICE_TOKEN = new InjectionToken<IConfigService>('ConfigService');
