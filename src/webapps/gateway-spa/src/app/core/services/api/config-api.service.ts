import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  ConfigStatus,
  ConfigValidationRequest,
  ConfigValidationResult,
  EffectiveConfig,
  PolicyCatalog,
} from '../../model/config.model';
import { IConfigService } from '../interface/config-service.interface';
import { GATEWAY_MANAGEMENT_URL } from './gateway-api.constants';

@Injectable()
export class ConfigApiService implements IConfigService {
  private readonly http = inject(HttpClient);

  getStatus(): Observable<ConfigStatus> {
    return this.http.get<ConfigStatus>(`${GATEWAY_MANAGEMENT_URL}/config/status`);
  }

  getEffective(): Observable<EffectiveConfig> {
    return this.http.get<EffectiveConfig>(`${GATEWAY_MANAGEMENT_URL}/config/effective`);
  }

  validate(request: ConfigValidationRequest): Observable<ConfigValidationResult> {
    return this.http.post<ConfigValidationResult>(`${GATEWAY_MANAGEMENT_URL}/config/validate`, request);
  }

  getPolicies(): Observable<PolicyCatalog> {
    return this.http.get<PolicyCatalog>(`${GATEWAY_MANAGEMENT_URL}/policies`);
  }
}
