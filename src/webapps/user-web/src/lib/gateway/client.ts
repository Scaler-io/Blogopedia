import 'server-only';
import { getServerEnv } from '@/lib/config/env';
import {
  GatewayClientError,
  type GatewayErrorEnvelope,
  isGatewayErrorEnvelope,
} from '@/lib/gateway/types';
import { CORRELATION_HEADER, resolveCorrelationId } from '@/lib/observability/correlation';
import { createRequestLogger } from '@/lib/observability/logger';

export const SUBSCRIPTION_KEY_HEADER = 'X-Blogopedia-Subscription-Key';
export const API_VERSION_HEADER = 'Api-Version';
export const CURRENT_API_VERSION = 'v1';

export interface GatewayFetchOptions {
  method?: 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE';
  query?: Record<string, string | number | boolean | undefined>;
  body?: unknown;
  bearerToken?: string;
  incomingHeaders?: Headers | null;
  correlationId?: string;
  timeoutMs?: number;
  cache?: RequestCache;
}

function buildGatewayUrl(
  baseUrl: string,
  path: string,
  query?: Record<string, string | number | boolean | undefined>,
): URL {
  const normalizedBase = baseUrl.endsWith('/') ? baseUrl : `${baseUrl}/`;
  const normalizedPath = path.startsWith('/') ? path.slice(1) : path;
  const url = new URL(normalizedPath, normalizedBase);

  if (query) {
    for (const [key, value] of Object.entries(query)) {
      if (value !== undefined) {
        url.searchParams.set(key, String(value));
      }
    }
  }

  return url;
}

function normalizeErrorEnvelope(
  payload: unknown,
  status: number,
  correlationId: string,
): GatewayErrorEnvelope {
  if (isGatewayErrorEnvelope(payload)) {
    return payload;
  }

  return {
    traceId: correlationId,
    code: `http_${status}`,
    message: status >= 500 ? 'Gateway request failed.' : 'Request could not be completed.',
    details: [],
  };
}

export async function gatewayFetch<TResponse>(
  path: string,
  options: GatewayFetchOptions = {},
): Promise<TResponse> {
  const env = getServerEnv();
  const correlationId = options.correlationId ?? resolveCorrelationId(options.incomingHeaders);
  const method = options.method ?? 'GET';
  const timeoutMs = options.timeoutMs ?? 10_000;
  const url = buildGatewayUrl(env.GATEWAY_INTERNAL_URL, path, options.query);
  const log = createRequestLogger(correlationId, { method, path });

  const requestHeaders = new Headers({
    Accept: 'application/json',
    [CORRELATION_HEADER]: correlationId,
  });

  if (options.bearerToken) {
    requestHeaders.set('Authorization', `Bearer ${options.bearerToken}`);
  }

  if (env.GATEWAY_SUBSCRIPTION_KEY) {
    requestHeaders.set(SUBSCRIPTION_KEY_HEADER, env.GATEWAY_SUBSCRIPTION_KEY);
  }

  if (!path.startsWith('/api/')) {
    requestHeaders.set(API_VERSION_HEADER, CURRENT_API_VERSION);
  }

  let serializedBody: string | undefined;
  if (options.body !== undefined) {
    requestHeaders.set('Content-Type', 'application/json');
    serializedBody = JSON.stringify(options.body);
  }

  const response = await fetch(url, {
    method,
    headers: requestHeaders,
    body: serializedBody,
    cache: options.cache,
    signal: AbortSignal.timeout(timeoutMs),
  });

  const contentType = response.headers.get('content-type') ?? '';
  const isJson = contentType.includes('application/json');
  const payload: unknown =
    response.status === 204 ? undefined : isJson ? await response.json() : await response.text();

  if (!response.ok) {
    const envelope = normalizeErrorEnvelope(payload, response.status, correlationId);
    log.warn(
      { status: response.status, code: envelope.code, traceId: envelope.traceId },
      'Gateway returned non-OK response',
    );
    throw new GatewayClientError(response.status, envelope, correlationId);
  }

  return payload as TResponse;
}
