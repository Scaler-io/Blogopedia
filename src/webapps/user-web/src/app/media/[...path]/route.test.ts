import { http, HttpResponse } from 'msw';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { server } from '../../../../tests/msw/server';
import { GET } from './route';

vi.mock('@/lib/auth/session', () => ({
  getAccessToken: vi.fn(),
}));

describe('User web media proxy', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('forwards same-origin media reads to Gateway with Api-Version', async () => {
    const { getAccessToken } = await import('@/lib/auth/session');
    vi.mocked(getAccessToken).mockResolvedValue(null);

    let version: string | null = null;
    server.use(
      http.get('http://localhost:5000/media/11111111-1111-1111-1111-111111111111/thumbnail', ({ request }) => {
        version = request.headers.get('Api-Version');
        return new HttpResponse(null, {
          status: 302,
          headers: { Location: 'http://127.0.0.1:10010/devstoreaccount1/media/thumb' },
        });
      }),
    );

    const response = await GET(
      new Request('http://localhost:4201/media/11111111-1111-1111-1111-111111111111/thumbnail'),
      { params: Promise.resolve({ path: ['11111111-1111-1111-1111-111111111111', 'thumbnail'] }) },
    );

    expect(response.status).toBe(302);
    expect(version).toBe('v1');
  });
});
