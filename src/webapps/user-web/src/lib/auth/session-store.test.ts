import { afterEach, describe, expect, it } from 'vitest';
import {
  acquireRefreshLock,
  readSession,
  resetMemorySessions,
  saveSession,
  type UserWebSession,
} from '@/lib/auth/session-store';

const sample: UserWebSession = {
  accessToken: 'access',
  refreshToken: 'refresh',
  idToken: 'id',
  expiresAt: Date.now() + 60_000,
  user: { sub: 'user-1', name: 'Ada', email: 'ada@blogopedia.test', roles: ['USER'] },
  permissions: ['post:read-published'],
};

describe('memory session store', () => {
  afterEach(() => {
    resetMemorySessions();
  });

  it('round-trips a session and serializes refresh locks', async () => {
    await saveSession('session-1', sample);
    await expect(readSession('session-1')).resolves.toMatchObject({ user: { sub: 'user-1' } });

    await expect(acquireRefreshLock('session-1')).resolves.toBe(true);
    await expect(acquireRefreshLock('session-1')).resolves.toBe(false);
  });
});
