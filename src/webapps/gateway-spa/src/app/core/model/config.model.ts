import { ClusterRequest } from './cluster.model';
import { RouteRequest } from './route.model';

export interface ConfigStatus {
  storedVersion: number;
  loadedVersion?: number | null;
  inSync: boolean;
  lastRefreshAt?: string | null;
  lastAttemptAt?: string | null;
  lastError?: string | null;
  apiCount: number;
  routeCount: number;
  clusterCount: number;
  subscriptionCount: number;
  liveRouteCount: number;
  liveClusterCount: number;
}

/** Raw YARP `RouteConfig` as served by this Gateway instance. */
export interface LiveRouteConfig {
  routeId: string;
  clusterId?: string | null;
  order?: number | null;
  authorizationPolicy?: string | null;
  match: { path?: string | null; methods?: string[] | null; hosts?: string[] | null };
  metadata?: Record<string, string> | null;
  [key: string]: unknown;
}

/** Raw YARP `ClusterConfig` as served by this Gateway instance. */
export interface LiveClusterConfig {
  clusterId: string;
  loadBalancingPolicy?: string | null;
  destinations?: Record<string, { address: string }> | null;
  [key: string]: unknown;
}

export interface EffectiveConfig {
  loadedVersion?: number | null;
  routes: LiveRouteConfig[];
  clusters: LiveClusterConfig[];
}

export interface ConfigValidationRequest {
  routes: RouteRequest[];
  clusters: ClusterRequest[];
}

export interface ConfigValidationResult {
  isValid: boolean;
  routeCount: number;
  clusterCount: number;
  errors: string[];
}

export interface PolicyCatalog {
  authorizationPatterns: string[];
  tenants: string[];
  adminPermissions: string[];
  userPermissions: string[];
  corsPolicies: string[];
  rateLimiterPolicies: string[];
  timeoutPolicies: string[];
  outputCachePolicies: string[];
  loadBalancingPolicies: string[];
}
