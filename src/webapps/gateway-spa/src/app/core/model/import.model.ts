import { ApiRequest } from './api.model';
import { ClusterRequest } from './cluster.model';
import { RouteRequest, RouteResponse } from './route.model';

/** `Operation`: one route per path and method. `Prefix`: one catch-all route. */
export type RouteMode = 'Operation' | 'Prefix';

export interface ImportPreviewRequest {
  openApiUrl: string;
  name: string;
  slug?: string | null;
  routeMode: RouteMode;
  pathPrefix?: string | null;
  defaultAuthPolicy?: string | null;
}

export interface ImportDraft {
  api: ApiRequest;
  cluster: ClusterRequest;
  routes: RouteRequest[];
  warnings: string[];
}

export interface ReimportRequest {
  routeMode: RouteMode;
  pathPrefix?: string | null;
  defaultAuthPolicy?: string | null;
  apply: boolean;
}

export interface ReimportDiff {
  apiId: string;
  applied: boolean;
  added: RouteRequest[];
  removed: RouteResponse[];
  unchanged: string[];
  warnings: string[];
}
