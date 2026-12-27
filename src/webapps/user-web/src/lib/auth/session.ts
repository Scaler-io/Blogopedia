import 'server-only';
import { cookies } from 'next/headers';
import * as client from 'openid-client';
import { ACCESS_TOKEN_REFRESH_SKEW_MS, SESSION_COOKIE, SESSION_TTL_SECONDS } from '@/lib/auth/constants';
import {
  decodeJwtPayload,
  permissionsFromClaims,
  rolesFromClaims,
} from '@/lib/auth/claims';
import { getOidcConfig } from '@/lib/auth/oidc';
import {
  acquireRefreshLock,
  deleteSession,
  readSession,
  releaseRefreshLock,
  saveSession,
  type UserWebSession,
} from '@/lib/auth/session-store';
import { getLogger } from '@/lib/observability/logger';
import { initialSessionState, type SessionState } from '@/store/slices/session-slice';

function toSessionState(session: UserWebSession | null): SessionState {
  if (!session) {
    return initialSessionState;
  }

  return {
    isAuthenticated: true,
    user: session.user,
    permissions: session.permissions,
  };
}

export function sessionFromTokens(tokens: client.TokenEndpointResponse & client.TokenEndpointResponseHelpers): UserWebSession {
  const claims = tokens.claims();
  const accessClaims = decodeJwtPayload(tokens.access_token);
  const expiresIn = typeof tokens.expires_in === 'number' ? tokens.expires_in : 300;
  const sub = claims?.sub ?? accessClaims.sub ?? '';
  const name = (typeof claims?.name === 'string' && claims.name) || accessClaims.name || sub;
  const email =
    (typeof claims?.email === 'string' && claims.email) ||
    accessClaims.email ||
    '';

  return {
    accessToken: tokens.access_token,
    refreshToken: tokens.refresh_token ?? '',
    idToken: tokens.id_token ?? '',
    expiresAt: Date.now() + expiresIn * 1000,
    user: {
      sub,
      name,
      email,
      roles: rolesFromClaims(accessClaims),
    },
    permissions: permissionsFromClaims(accessClaims),
  };
}

async function refreshSession(sessionId: string, session: UserWebSession): Promise<UserWebSession | null> {
  if (!session.refreshToken) {
    await deleteSession(sessionId);
    return null;
  }

  const locked = await acquireRefreshLock(sessionId);
  if (!locked) {
    await new Promise((resolve) => setTimeout(resolve, 150));
    return readSession(sessionId);
  }

  try {
    const latest = (await readSession(sessionId)) ?? session;
    if (latest.expiresAt - ACCESS_TOKEN_REFRESH_SKEW_MS > Date.now()) {
      return latest;
    }

    const config = await getOidcConfig();
    const tokens = await client.refreshTokenGrant(config, latest.refreshToken);
    const refreshed = sessionFromTokens(tokens);
    if (!refreshed.refreshToken) {
      refreshed.refreshToken = latest.refreshToken;
    }
    await saveSession(sessionId, refreshed);
    return refreshed;
  } catch (error) {
    getLogger().warn({ err: error }, 'User web session refresh failed');
    await deleteSession(sessionId);
    return null;
  } finally {
    await releaseRefreshLock(sessionId);
  }
}

export async function getSessionId(): Promise<string | null> {
  const jar = await cookies();
  return jar.get(SESSION_COOKIE)?.value ?? null;
}

export async function getCurrentSession(): Promise<UserWebSession | null> {
  const sessionId = await getSessionId();
  if (!sessionId) {
    return null;
  }

  const session = await readSession(sessionId);
  if (!session) {
    return null;
  }

  if (session.expiresAt - ACCESS_TOKEN_REFRESH_SKEW_MS > Date.now()) {
    return session;
  }

  return refreshSession(sessionId, session);
}

export async function getSessionState(): Promise<SessionState> {
  try {
    return toSessionState(await getCurrentSession());
  } catch (error) {
    getLogger().warn({ err: error }, 'User web session could not be loaded');
    return initialSessionState;
  }
}

export async function getAccessToken(): Promise<string | null> {
  const session = await getCurrentSession();
  return session?.accessToken ?? null;
}

export async function persistNewSession(session: UserWebSession): Promise<string> {
  const sessionId = crypto.randomUUID();
  await saveSession(sessionId, session, SESSION_TTL_SECONDS);
  return sessionId;
}

export async function clearCurrentSession(): Promise<UserWebSession | null> {
  const sessionId = await getSessionId();
  if (!sessionId) {
    return null;
  }

  const session = await readSession(sessionId);
  await deleteSession(sessionId);
  return session;
}
