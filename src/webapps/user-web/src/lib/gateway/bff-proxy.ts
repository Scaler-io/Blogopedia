import 'server-only';
import { NextResponse } from 'next/server';
import { getAccessToken } from '@/lib/auth/session';
import { isTrustedOrigin } from '@/lib/auth/origin';
import { getServerEnv } from '@/lib/config/env';
import { SUBSCRIPTION_KEY_HEADER } from '@/lib/gateway/client';
import { CORRELATION_HEADER, resolveCorrelationId } from '@/lib/observability/correlation';

export const API_VERSION_HEADER = 'Api-Version';
export const CURRENT_API_VERSION = 'v1';

const HOP_BY_HOP = new Set([
  'connection',
  'keep-alive',
  'proxy-authenticate',
  'proxy-authorization',
  'te',
  'trailers',
  'transfer-encoding',
  'upgrade',
  'host',
  'cookie',
  'content-length',
]);

export function resolveGatewayPath(path: string[], fromApiV1: boolean): { gatewayPath: string; sendApiVersion: boolean } {
  if (!fromApiV1) {
    return { gatewayPath: `/media/${path.join('/')}`, sendApiVersion: true };
  }

  if (path[0] === 'media') {
    return { gatewayPath: `/media/${path.slice(1).join('/')}`, sendApiVersion: true };
  }

  return { gatewayPath: `/api/v1/${path.join('/')}`, sendApiVersion: false };
}

export async function proxyToGateway(request: Request, path: string[], fromApiV1: boolean) {
  if (!['GET', 'HEAD'].includes(request.method) && !isTrustedOrigin(request)) {
    return NextResponse.json(
      {
        traceId: resolveCorrelationId(request.headers),
        code: 'forbidden',
        message: 'Invalid origin.',
        details: [],
      },
      { status: 403 },
    );
  }

  const env = getServerEnv();
  const incoming = new URL(request.url);
  const resolved = resolveGatewayPath(path, fromApiV1);
  const gatewayPath = `${resolved.gatewayPath}${incoming.search}`;
  const target = new URL(
    gatewayPath,
    env.GATEWAY_INTERNAL_URL.endsWith('/') ? env.GATEWAY_INTERNAL_URL : `${env.GATEWAY_INTERNAL_URL}/`,
  );
  const correlationId = resolveCorrelationId(request.headers);
  const headers = new Headers();

  request.headers.forEach((value, key) => {
    if (!HOP_BY_HOP.has(key.toLowerCase())) {
      headers.set(key, value);
    }
  });
  headers.set(CORRELATION_HEADER, correlationId);
  headers.delete(SUBSCRIPTION_KEY_HEADER);
  headers.delete(API_VERSION_HEADER);
  if (env.GATEWAY_SUBSCRIPTION_KEY) {
    headers.set(SUBSCRIPTION_KEY_HEADER, env.GATEWAY_SUBSCRIPTION_KEY);
  }
  if (resolved.sendApiVersion) {
    headers.set(API_VERSION_HEADER, CURRENT_API_VERSION);
  }

  const accessToken = await getAccessToken();
  if (accessToken) {
    headers.set('Authorization', `Bearer ${accessToken}`);
  } else {
    headers.delete('Authorization');
  }

  const body = request.method === 'GET' || request.method === 'HEAD' ? undefined : await request.arrayBuffer();
  const upstream = await fetch(target, {
    method: request.method,
    headers,
    body,
    redirect: 'manual',
    cache: 'no-store',
  });

  const responseHeaders = new Headers();
  upstream.headers.forEach((value, key) => {
    if (!HOP_BY_HOP.has(key.toLowerCase())) {
      responseHeaders.set(key, value);
    }
  });
  responseHeaders.set(CORRELATION_HEADER, correlationId);

  return new NextResponse(upstream.body, {
    status: upstream.status,
    headers: responseHeaders,
  });
}
