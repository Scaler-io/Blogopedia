import 'server-only';
import { jwtVerify, SignJWT } from 'jose';
import { requireAuthSecrets } from '@/lib/config/env';

function secretKey(): Uint8Array {
  return new TextEncoder().encode(requireAuthSecrets().sessionSecret);
}

export async function sealJson(payload: Record<string, unknown>, maxAgeSeconds: number): Promise<string> {
  return new SignJWT(payload)
    .setProtectedHeader({ alg: 'HS256' })
    .setIssuedAt()
    .setExpirationTime(`${maxAgeSeconds}s`)
    .sign(secretKey());
}

export async function unsealJson<T extends Record<string, unknown>>(token: string): Promise<T | null> {
  try {
    const { payload } = await jwtVerify(token, secretKey());
    return payload as T;
  } catch {
    return null;
  }
}

export function randomId(): string {
  return crypto.randomUUID();
}
