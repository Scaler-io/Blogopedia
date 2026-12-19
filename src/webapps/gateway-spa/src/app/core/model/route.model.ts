import { AuditFields, StringMap } from './common.model';

export type HeaderMatchMode = 'ExactHeader' | 'HeaderPrefix' | 'Contains' | 'NotContains' | 'Exists' | 'NotExists';
export type QueryParameterMatchMode = 'Exact' | 'Contains' | 'NotContains' | 'Prefix' | 'Exists';

export interface RouteHeaderMatch {
  name: string;
  values?: string[] | null;
  mode?: HeaderMatchMode;
  isCaseSensitive?: boolean;
}

export interface RouteQueryParameterMatch {
  name: string;
  values?: string[] | null;
  mode?: QueryParameterMatchMode;
  isCaseSensitive?: boolean;
}

/** YARP `RouteMatch`. */
export interface RouteMatch {
  path?: string | null;
  methods?: string[] | null;
  hosts?: string[] | null;
  headers?: RouteHeaderMatch[] | null;
  queryParameters?: RouteQueryParameterMatch[] | null;
}

export interface RouteRequest {
  routeId: string;
  clusterId: string;
  order?: number | null;
  enabled: boolean;
  match: RouteMatch;
  authorizationPolicy?: string | null;
  corsPolicy?: string | null;
  rateLimiterPolicy?: string | null;
  timeoutPolicy?: string | null;
  /** `hh:mm:ss`. */
  timeout?: string | null;
  maxRequestBodySize?: number | null;
  outputCachePolicy?: string | null;
  transforms?: StringMap[] | null;
  metadata?: StringMap | null;
}

export interface RouteResponse extends RouteRequest, AuditFields {
  id: string;
  apiId: string;
}

export const HTTP_METHODS = ['GET', 'POST', 'PUT', 'PATCH', 'DELETE', 'HEAD', 'OPTIONS'] as const;
