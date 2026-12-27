import 'server-only';
import { createClient, type RedisClientType } from 'redis';
import { getServerEnv } from '@/lib/config/env';
import {
  SESSION_KEY_PREFIX,
  SESSION_LOCK_PREFIX,
  SESSION_TTL_SECONDS,
} from '@/lib/auth/constants';
import type { SessionUserSummary } from '@/store/slices/session-slice';

export interface UserWebSession {
  accessToken: string;
  refreshToken: string;
  idToken: string;
  expiresAt: number;
  user: SessionUserSummary;
  permissions: string[];
}

const memorySessions = new Map<string, { value: UserWebSession; expiresAt: number }>();
const memoryLocks = new Map<string, number>();

let redisClient: RedisClientType | null = null;
let redisConnecting: Promise<RedisClientType> | null = null;

function shouldUseMemoryStore(): boolean {
  return process.env.NODE_ENV === 'test' || process.env.USER_WEB_SESSION_STORE === 'memory';
}

async function getRedis(): Promise<RedisClientType> {
  if (redisClient?.isOpen) {
    return redisClient;
  }

  if (!redisConnecting) {
    const env = getServerEnv();
    const client: RedisClientType = createClient({
      socket: {
        host: env.REDIS_HOST,
        port: env.REDIS_PORT,
      },
      password: env.REDIS_PASSWORD || undefined,
    });
    redisConnecting = client.connect().then(() => {
      redisClient = client;
      return client;
    });
  }

  return redisConnecting;
}

function sessionKey(sessionId: string): string {
  return `${SESSION_KEY_PREFIX}${sessionId}`;
}

function lockKey(sessionId: string): string {
  return `${SESSION_LOCK_PREFIX}${sessionId}`;
}

export async function saveSession(
  sessionId: string,
  session: UserWebSession,
  ttlSeconds = SESSION_TTL_SECONDS,
): Promise<void> {
  if (shouldUseMemoryStore()) {
    memorySessions.set(sessionId, { value: session, expiresAt: Date.now() + ttlSeconds * 1000 });
    return;
  }

  const redis = await getRedis();
  await redis.set(sessionKey(sessionId), JSON.stringify(session), { EX: ttlSeconds });
}

export async function readSession(sessionId: string): Promise<UserWebSession | null> {
  if (shouldUseMemoryStore()) {
    const entry = memorySessions.get(sessionId);
    if (!entry) {
      return null;
    }
    if (entry.expiresAt <= Date.now()) {
      memorySessions.delete(sessionId);
      return null;
    }
    return entry.value;
  }

  const redis = await getRedis();
  const raw = await redis.get(sessionKey(sessionId));
  return raw ? (JSON.parse(raw) as UserWebSession) : null;
}

export async function deleteSession(sessionId: string): Promise<void> {
  if (shouldUseMemoryStore()) {
    memorySessions.delete(sessionId);
    memoryLocks.delete(sessionId);
    return;
  }

  const redis = await getRedis();
  await redis.del(sessionKey(sessionId));
  await redis.del(lockKey(sessionId));
}

export async function acquireRefreshLock(sessionId: string, ttlSeconds = 10): Promise<boolean> {
  if (shouldUseMemoryStore()) {
    const expiresAt = memoryLocks.get(sessionId) ?? 0;
    if (expiresAt > Date.now()) {
      return false;
    }
    memoryLocks.set(sessionId, Date.now() + ttlSeconds * 1000);
    return true;
  }

  const redis = await getRedis();
  const result = await redis.set(lockKey(sessionId), '1', { NX: true, EX: ttlSeconds });
  return result === 'OK';
}

export async function releaseRefreshLock(sessionId: string): Promise<void> {
  if (shouldUseMemoryStore()) {
    memoryLocks.delete(sessionId);
    return;
  }

  const redis = await getRedis();
  await redis.del(lockKey(sessionId));
}

export function resetMemorySessions(): void {
  memorySessions.clear();
  memoryLocks.clear();
}
