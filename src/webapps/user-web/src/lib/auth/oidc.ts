import 'server-only';
import http from 'node:http';
import https from 'node:https';
import * as client from 'openid-client';
import { getServerEnv, requireAuthSecrets } from '@/lib/config/env';
import { OIDC_SCOPES } from '@/lib/auth/constants';

let cachedConfig: client.Configuration | null = null;

function trimSlash(value: string): string {
  return value.endsWith('/') ? value.slice(0, -1) : value;
}

function rewriteUrl(value: string | undefined, from: string, to: string): string | undefined {
  if (!value) {
    return value;
  }
  return value.startsWith(from) ? `${to}${value.slice(from.length)}` : value;
}

function rewriteMetadata(
  metadata: client.ServerMetadata,
  internalUrl: string,
  publicUrl: string,
): client.ServerMetadata {
  const rewritten: Record<string, unknown> = {
    ...metadata,
    issuer: publicUrl,
  };

  for (const [key, value] of Object.entries(metadata)) {
    if (typeof value === 'string') {
      rewritten[key] = rewriteUrl(value, internalUrl, publicUrl) ?? value;
    }
  }

  rewritten.issuer = publicUrl;
  rewritten.authorization_endpoint = `${publicUrl}/connect/authorize`;
  rewritten.end_session_endpoint = `${publicUrl}/connect/endsession`;
  rewritten.token_endpoint = `${publicUrl}/connect/token`;
  rewritten.userinfo_endpoint = `${publicUrl}/connect/userinfo`;
  rewritten.revocation_endpoint = `${publicUrl}/connect/revocation`;
  rewritten.jwks_uri = `${publicUrl}/.well-known/openid-configuration/jwks`;
  return rewritten as client.ServerMetadata;
}

function headerRecord(headers: HeadersInit | undefined): Record<string, string> {
  const result: Record<string, string> = {};
  new Headers(headers).forEach((value, key) => {
    result[key] = value;
  });
  return result;
}

async function bodyBuffer(body: client.CustomFetchOptions['body']): Promise<Buffer | undefined> {
  if (body == null) {
    return undefined;
  }
  if (typeof body === 'string') {
    return Buffer.from(body);
  }
  if (body instanceof URLSearchParams) {
    return Buffer.from(body.toString());
  }
  if (body instanceof ArrayBuffer) {
    return Buffer.from(body);
  }
  if (ArrayBuffer.isView(body)) {
    return Buffer.from(body.buffer, body.byteOffset, body.byteLength);
  }
  if (typeof Blob !== 'undefined' && body instanceof Blob) {
    return Buffer.from(await body.arrayBuffer());
  }
  return Buffer.from(String(body));
}

async function fetchWithPublicHost(
  target: string,
  publicHost: string,
  options: client.CustomFetchOptions,
): Promise<Response> {
  const url = new URL(target);
  const transport = url.protocol === 'https:' ? https : http;
  const headers = headerRecord(options.headers);
  headers.host = publicHost;
  const body = await bodyBuffer(options.body);
  if (body && headers['content-length'] == null) {
    headers['content-length'] = String(body.length);
  }

  return new Promise((resolve, reject) => {
    const request = transport.request(
      {
        protocol: url.protocol,
        hostname: url.hostname,
        port: url.port,
        path: `${url.pathname}${url.search}`,
        method: options.method ?? 'GET',
        headers,
      },
      (response) => {
        const chunks: Buffer[] = [];
        response.on('data', (chunk) => {
          chunks.push(Buffer.isBuffer(chunk) ? chunk : Buffer.from(chunk));
        });
        response.on('end', () => {
          const responseHeaders = new Headers();
          for (const [key, value] of Object.entries(response.headers)) {
            if (Array.isArray(value)) {
              for (const item of value) {
                responseHeaders.append(key, item);
              }
            } else if (value != null) {
              responseHeaders.set(key, value);
            }
          }
          resolve(
            new Response(Buffer.concat(chunks), {
              status: response.statusCode ?? 500,
              statusText: response.statusMessage,
              headers: responseHeaders,
            }),
          );
        });
      },
    );

    request.on('error', reject);
    options.signal?.addEventListener('abort', () => {
      request.destroy();
      reject(options.signal?.reason ?? new Error('The Identity Server request was aborted.'));
    });
    if (body) {
      request.write(body);
    }
    request.end();
  });
}

export async function getOidcConfig(): Promise<client.Configuration> {
  if (cachedConfig) {
    return cachedConfig;
  }

  const env = getServerEnv();
  const { clientSecret } = requireAuthSecrets(env);
  const internalUrl = trimSlash(env.IDENTITY_SERVER_INTERNAL_URL);
  const publicUrl = trimSlash(env.IDENTITY_SERVER_PUBLIC_URL);
  const discovery = await fetch(`${internalUrl}/.well-known/openid-configuration`, {
    cache: 'no-store',
  });
  if (!discovery.ok) {
    throw new Error('Identity Server discovery failed.');
  }

  const metadata = rewriteMetadata(
    (await discovery.json()) as client.ServerMetadata,
    internalUrl,
    publicUrl,
  );
  const config = new client.Configuration(metadata, env.OIDC_CLIENT_ID, clientSecret);
  if (internalUrl.startsWith('http://') || publicUrl.startsWith('http://')) {
    client.allowInsecureRequests(config);
  }

  const publicHost = new URL(publicUrl).host;
  config[client.customFetch] = async (url, options) => {
    const target = url.startsWith(publicUrl) ? `${internalUrl}${url.slice(publicUrl.length)}` : url;
    if (target.startsWith(internalUrl) && publicUrl !== internalUrl) {
      return fetchWithPublicHost(target, publicHost, options);
    }

    return fetch(target, {
      method: options.method,
      headers: options.headers,
      body: options.body,
      redirect: options.redirect,
      signal: options.signal,
      duplex: options.duplex,
    } as RequestInit);
  };

  cachedConfig = config;
  return config;
}

export function oidcScopes(): string {
  return OIDC_SCOPES;
}

export function resetOidcConfig(): void {
  cachedConfig = null;
}
