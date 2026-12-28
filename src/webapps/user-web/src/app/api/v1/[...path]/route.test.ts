import { http, HttpResponse } from 'msw';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { CORRELATION_HEADER } from '@/lib/observability/correlation';
import { server } from '../../../../../tests/msw/server';
import { GET, POST } from './route';

vi.mock('@/lib/auth/session', () => ({
  getAccessToken: vi.fn(),
}));

describe('User web Gateway proxy', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('forwards the session bearer and correlation id to Gateway', async () => {
    const { getAccessToken } = await import('@/lib/auth/session');
    vi.mocked(getAccessToken).mockResolvedValue('server-access-token');

    let authorization: string | null = null;
    let correlation: string | null = null;
    server.use(
      http.get('http://localhost:5000/api/v1/content/categories', ({ request }) => {
        authorization = request.headers.get('authorization');
        correlation = request.headers.get(CORRELATION_HEADER);
        return HttpResponse.json([{ slug: 'distributed-systems' }]);
      }),
    );

    const response = await GET(
      new Request('http://localhost:4201/api/v1/content/categories', {
        headers: { [CORRELATION_HEADER]: 'corr-proxy-1' },
      }),
      { params: Promise.resolve({ path: ['content', 'categories'] }) },
    );

    expect(response.status).toBe(200);
    expect(authorization).toBe('Bearer server-access-token');
    expect(correlation).toBe('corr-proxy-1');
    await expect(response.json()).resolves.toEqual([{ slug: 'distributed-systems' }]);
  });

  it('forwards media calls to the versionless Gateway path with Api-Version', async () => {
    const { getAccessToken } = await import('@/lib/auth/session');
    vi.mocked(getAccessToken).mockResolvedValue('server-access-token');

    let version: string | null = null;
    server.use(
      http.get('http://localhost:5000/media/00000000-0000-0000-0000-000000000000', ({ request }) => {
        version = request.headers.get('Api-Version');
        return HttpResponse.json({ mediaId: '00000000-0000-0000-0000-000000000000' });
      }),
    );

    const response = await GET(
      new Request('http://localhost:4201/api/v1/media/00000000-0000-0000-0000-000000000000'),
      { params: Promise.resolve({ path: ['media', '00000000-0000-0000-0000-000000000000'] }) },
    );

    expect(response.status).toBe(200);
    expect(version).toBe('v1');
  });

  it('rejects mutating calls from an untrusted origin', async () => {
    const response = await POST(
      new Request('http://localhost:4201/api/v1/content/posts', {
        method: 'POST',
        headers: { origin: 'https://evil.example' },
        body: JSON.stringify({ title: 'Nope' }),
      }),
      { params: Promise.resolve({ path: ['content', 'posts'] }) },
    );

    expect(response.status).toBe(403);
    await expect(response.json()).resolves.toMatchObject({ code: 'forbidden' });
  });
});
