import { NextResponse } from 'next/server';
import { getAccessToken } from '@/lib/auth/session';
import { isTrustedOrigin } from '@/lib/auth/origin';
import { getServerEnv } from '@/lib/config/env';
import { CORRELATION_HEADER, resolveCorrelationId } from '@/lib/observability/correlation';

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

async function proxy(request: Request, path: string[]) {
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
  const gatewayPath = `/api/v1/${path.join('/')}${incoming.search}`;
  const target = new URL(gatewayPath, env.GATEWAY_INTERNAL_URL.endsWith('/') ? env.GATEWAY_INTERNAL_URL : `${env.GATEWAY_INTERNAL_URL}/`);
  const correlationId = resolveCorrelationId(request.headers);
  const headers = new Headers();

  request.headers.forEach((value, key) => {
    if (!HOP_BY_HOP.has(key.toLowerCase())) {
      headers.set(key, value);
    }
  });
  headers.set(CORRELATION_HEADER, correlationId);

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

export async function GET(request: Request, context: { params: Promise<{ path: string[] }> }) {
  const { path } = await context.params;
  return proxy(request, path);
}

export async function HEAD(request: Request, context: { params: Promise<{ path: string[] }> }) {
  const { path } = await context.params;
  return proxy(request, path);
}

export async function POST(request: Request, context: { params: Promise<{ path: string[] }> }) {
  const { path } = await context.params;
  return proxy(request, path);
}

export async function PUT(request: Request, context: { params: Promise<{ path: string[] }> }) {
  const { path } = await context.params;
  return proxy(request, path);
}

export async function PATCH(request: Request, context: { params: Promise<{ path: string[] }> }) {
  const { path } = await context.params;
  return proxy(request, path);
}

export async function DELETE(request: Request, context: { params: Promise<{ path: string[] }> }) {
  const { path } = await context.params;
  return proxy(request, path);
}
