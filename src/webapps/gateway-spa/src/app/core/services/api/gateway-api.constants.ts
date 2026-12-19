import { HttpParams } from '@angular/common/http';
import { environment } from '../../../../environments/environment';

/** Management API root on Gateway. */
export const GATEWAY_MANAGEMENT_URL = `${environment.gatewayBaseUrl}/gateway`;

/** Builds query params, skipping empty values. */
export function toHttpParams(values: Record<string, string | number | null | undefined>): HttpParams {
  return Object.entries(values).reduce(
    (params, [key, value]) => (value === null || value === undefined || value === '' ? params : params.set(key, value)),
    new HttpParams(),
  );
}
