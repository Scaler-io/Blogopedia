/** Tints a KPI icon tile and change pill. */
export type MetricTone = 'accent' | 'warn' | 'info';

/** `PagedResponse<T>` from `Blogopedia.Contracts`. */
export interface PagedResponse<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface PageQuery {
  page: number;
  pageSize: number;
  search?: string;
}

/** Error envelope returned by every Blogopedia API. */
export interface ApiErrorResponse {
  traceId: string;
  code: string;
  message: string;
  details: { field: string; issue: string }[];
}

/** Audit columns shared by stored gateway entities. */
export interface AuditFields {
  configVersion: number;
  createdAt: string;
  createdBy: string;
  updatedAt: string;
  updatedBy: string;
}

export type StringMap = Record<string, string>;
