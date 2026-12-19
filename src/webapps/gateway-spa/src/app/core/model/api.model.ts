import { ClusterResponse } from './cluster.model';
import { AuditFields } from './common.model';
import { RouteResponse } from './route.model';

export type ApiStatus = 'Draft' | 'Published' | 'Disabled';

export const API_STATUSES: readonly ApiStatus[] = ['Draft', 'Published', 'Disabled'];

export interface ApiRequest {
  name: string;
  slug: string;
  description?: string | null;
  openApiUrl?: string | null;
  basePath?: string | null;
  subscriptionRequired: boolean;
}

export interface ApiSummary {
  id: string;
  name: string;
  slug: string;
  status: ApiStatus;
  subscriptionRequired: boolean;
  routeCount: number;
  clusterId?: string | null;
  openApiUrl?: string | null;
  lastImportedAt?: string | null;
  updatedAt: string;
  updatedBy: string;
}

export interface ApiDetail extends ApiRequest, AuditFields {
  id: string;
  status: ApiStatus;
  lastImportedAt?: string | null;
  clusters: ClusterResponse[];
  routes: RouteResponse[];
}

export interface ApiListQuery {
  page: number;
  pageSize: number;
  status?: ApiStatus | null;
  search?: string | null;
}
