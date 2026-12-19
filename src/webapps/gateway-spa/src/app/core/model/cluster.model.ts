import { AuditFields, StringMap } from './common.model';

export interface DestinationRequest {
  name: string;
  address: string;
  health?: string | null;
  host?: string | null;
  metadata?: StringMap | null;
}

export interface DestinationResponse extends DestinationRequest {
  id: string;
}

/** YARP `SessionAffinityConfig`. Cookie settings are edited in the advanced JSON tab. */
export interface SessionAffinityConfig {
  enabled?: boolean | null;
  policy?: string | null;
  failurePolicy?: string | null;
  affinityKeyName: string;
  cookie?: Record<string, unknown> | null;
}

export interface ActiveHealthCheckConfig {
  enabled?: boolean | null;
  interval?: string | null;
  timeout?: string | null;
  policy?: string | null;
  path?: string | null;
  query?: string | null;
}

export interface PassiveHealthCheckConfig {
  enabled?: boolean | null;
  policy?: string | null;
  reactivationPeriod?: string | null;
}

/** YARP `HealthCheckConfig`. */
export interface HealthCheckConfig {
  active?: ActiveHealthCheckConfig | null;
  passive?: PassiveHealthCheckConfig | null;
  availableDestinationsPolicy?: string | null;
}

/** YARP `HttpClientConfig`. */
export interface HttpClientConfig {
  sslProtocols?: string | null;
  dangerousAcceptAnyServerCertificate?: boolean | null;
  maxConnectionsPerServer?: number | null;
  enableMultipleHttp2Connections?: boolean | null;
  requestHeaderEncoding?: string | null;
  responseHeaderEncoding?: string | null;
  webProxy?: Record<string, unknown> | null;
}

/** YARP `ForwarderRequestConfig`. */
export interface ForwarderRequestConfig {
  activityTimeout?: string | null;
  version?: string | null;
  versionPolicy?: 'RequestVersionOrLower' | 'RequestVersionOrHigher' | 'RequestVersionExact' | null;
  allowResponseBuffering?: boolean | null;
}

export interface ClusterRequest {
  clusterId: string;
  apiId?: string | null;
  loadBalancingPolicy?: string | null;
  sessionAffinity?: SessionAffinityConfig | null;
  healthCheck?: HealthCheckConfig | null;
  httpClient?: HttpClientConfig | null;
  httpRequest?: ForwarderRequestConfig | null;
  metadata?: StringMap | null;
  destinations: DestinationRequest[];
}

export interface ClusterResponse extends Omit<ClusterRequest, 'destinations'>, AuditFields {
  id: string;
  destinations: DestinationResponse[];
  routeIds: string[];
}

export interface ClusterSummary {
  id: string;
  clusterId: string;
  apiId?: string | null;
  loadBalancingPolicy?: string | null;
  destinationCount: number;
  routeCount: number;
  updatedAt: string;
  updatedBy: string;
}
