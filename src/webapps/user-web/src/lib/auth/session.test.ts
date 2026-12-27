import { beforeEach, describe, expect, it, vi } from 'vitest';
import { ACCESS_TOKEN_REFRESH_SKEW_MS, SESSION_COOKIE } from '@/lib/auth/constants';
import { getOidcConfig } from '@/lib/auth/oidc';
import { getCurrentSession, getSessionState, sessionFromTokens } from '@/lib/auth/session';
import { resetMemorySessions, saveSession, type UserWebSession } from '@/lib/auth/session-store';
import * as client from 'openid-client';

const cookieGet = vi.fn();

vi.mock('next/headers', () => ({
  cookies: async () => ({
    get: cookieGet,
  }),
}));

vi.mock('@/lib/auth/oidc', () => ({
  getOidcConfig: vi.fn(),
}));

vi.mock('openid-client', async () => {
  const actual = await vi.importActual<typeof import('openid-client')>('openid-client');
  return {
    ...actual,
    refreshTokenGrant: vi.fn(),
  };
});

const sample = (overrides: Partial<UserWebSession> = {}): UserWebSession => ({
  accessToken: 'access-token',
  refreshToken: 'refresh-token',
  idToken: 'id-token',
  expiresAt: Date.now() + 10 * 60_000,
  user: { sub: 'user-1', name: 'Ada', email: 'ada@blogopedia.test', roles: ['USER'] },
  permissions: ['post:read-published'],
  ...overrides,
});

describe('User web session', () => {
  beforeEach(() => {
    resetMemorySessions();
    cookieGet.mockReset();
  });

  it('returns the current session while the access token is still fresh', async () => {
    cookieGet.mockImplementation((name: string) =>
      name === SESSION_COOKIE ? { value: 'session-1' } : undefined,
    );
    await saveSession('session-1', sample());

    await expect(getCurrentSession()).resolves.toMatchObject({ user: { sub: 'user-1' } });
    await expect(getSessionState()).resolves.toMatchObject({
      isAuthenticated: true,
      user: { name: 'Ada' },
    });
  });

  it('refreshes a near-expiry session and stores the rotated tokens', async () => {
    cookieGet.mockImplementation((name: string) =>
      name === SESSION_COOKIE ? { value: 'session-1' } : undefined,
    );
    await saveSession(
      'session-1',
      sample({ expiresAt: Date.now() + ACCESS_TOKEN_REFRESH_SKEW_MS / 2 }),
    );

    vi.mocked(getOidcConfig).mockResolvedValue({} as never);
    vi.mocked(client.refreshTokenGrant).mockResolvedValue({
      access_token: 'access-2',
      refresh_token: 'refresh-2',
      id_token: 'id-2',
      expires_in: 300,
      claims: () => ({ sub: 'user-1', name: 'Ada', email: 'ada@blogopedia.test' }),
    } as never);

    await expect(getCurrentSession()).resolves.toMatchObject({
      accessToken: 'access-2',
      refreshToken: 'refresh-2',
    });
    expect(client.refreshTokenGrant).toHaveBeenCalledOnce();
  });

  it('builds a session summary from token claims', () => {
    const accessPayload = Buffer.from(
      JSON.stringify({
        sub: 'user-2',
        name: 'Grace',
        email: 'grace@blogopedia.test',
        role: ['USER', 'Content-Creator'],
        permission: ['post:create', 'post:read-own'],
      }),
    ).toString('base64url');

    const session = sessionFromTokens({
      access_token: `header.${accessPayload}.sig`,
      refresh_token: 'refresh',
      id_token: 'id',
      expires_in: 120,
      claims: () => ({ sub: 'user-2', name: 'Grace', email: 'grace@blogopedia.test' }),
    } as never);

    expect(session.user.roles).toEqual(['USER', 'Content-Creator']);
    expect(session.permissions).toEqual(['post:create', 'post:read-own']);
    expect(session.expiresAt).toBeGreaterThan(Date.now());
  });
});
