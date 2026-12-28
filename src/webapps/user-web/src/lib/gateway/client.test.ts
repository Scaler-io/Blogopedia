import { http, HttpResponse } from 'msw';
import { describe, expect, it } from 'vitest';
import { parseServerEnv } from '@/lib/config/env';
import { gatewayFetch } from '@/lib/gateway/client';
import { GatewayClientError } from '@/lib/gateway/types';
import { API_VERSION_HEADER, SUBSCRIPTION_KEY_HEADER } from '@/lib/gateway/client';
import { CORRELATION_HEADER } from '@/lib/observability/correlation';
import { server } from '../../../tests/msw/server';

describe('gatewayFetch and env validation', () => {
  it('applies defaults for local development and rejects invalid URLs', () => {
    const parsed = parseServerEnv({ NODE_ENV: 'test' });
    expect(parsed.GATEWAY_INTERNAL_URL).toBe('http://localhost:5000');
    expect(parsed.OTEL_ENABLED).toBe(false);

    expect(() =>
      parseServerEnv({
        NODE_ENV: 'test',
        GATEWAY_INTERNAL_URL: 'not-a-valid-url',
      }),
    ).toThrow();
  });

  it('forwards X-Correlation-Id and bearer token to Gateway', async () => {
    let receivedCorrelation: string | null = null;
    let receivedAuth: string | null = null;

    server.use(
      http.get('http://localhost:5000/api/v1/content/categories', ({ request }) => {
        receivedCorrelation = request.headers.get(CORRELATION_HEADER);
        receivedAuth = request.headers.get('authorization');
        return HttpResponse.json([{ slug: 'platform-security' }]);
      }),
    );

    const incoming = new Headers({ [CORRELATION_HEADER]: 'corr-test-123' });
    const result = await gatewayFetch<{ slug: string }[]>('/api/v1/content/categories', {
      incomingHeaders: incoming,
      bearerToken: 'test-access-token',
    });

    expect(result).toEqual([{ slug: 'platform-security' }]);
    expect(receivedCorrelation).toBe('corr-test-123');
    expect(receivedAuth).toBe('Bearer test-access-token');
  });

  it('forwards the Gateway subscription key from server env', async () => {
    let receivedKey: string | null = null;
    let receivedVersion: string | null = null;
    process.env.GATEWAY_SUBSCRIPTION_KEY = 'test-subscription-key';

    server.use(
      http.get('http://localhost:5000/media/00000000-0000-0000-0000-000000000000', ({ request }) => {
        receivedKey = request.headers.get(SUBSCRIPTION_KEY_HEADER);
        receivedVersion = request.headers.get(API_VERSION_HEADER);
        return HttpResponse.json({ mediaId: '00000000-0000-0000-0000-000000000000' });
      }),
    );

    await gatewayFetch('/media/00000000-0000-0000-0000-000000000000');

    expect(receivedKey).toBe('test-subscription-key');
    expect(receivedVersion).toBe('v1');
    delete process.env.GATEWAY_SUBSCRIPTION_KEY;
  });

  it('maps Blogopedia error envelopes into GatewayClientError', async () => {
    server.use(
      http.post('http://localhost:5000/api/v1/content/posts', () =>
        HttpResponse.json(
          {
            traceId: 'trace-abc-999',
            code: 'validation_failed',
            message: 'Post validation failed.',
            details: [{ field: 'title', issue: 'Title is required.' }],
          },
          { status: 400 },
        ),
      ),
    );

    await expect(
      gatewayFetch('/api/v1/content/posts', {
        method: 'POST',
        body: { title: '' },
        correlationId: 'corr-err-1',
      }),
    ).rejects.toMatchObject({
      name: 'GatewayClientError',
      status: 400,
      correlationId: 'corr-err-1',
      envelope: {
        traceId: 'trace-abc-999',
        code: 'validation_failed',
        message: 'Post validation failed.',
        details: [{ field: 'title', issue: 'Title is required.' }],
      },
    } satisfies Partial<GatewayClientError>);
  });
});
