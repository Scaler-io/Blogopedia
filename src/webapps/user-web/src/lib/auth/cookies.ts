import 'server-only';
import { getServerEnv } from '@/lib/config/env';

export function cookieSecure(): boolean {
  const siteUrl = getServerEnv().SITE_URL;
  return siteUrl.startsWith('https://');
}

export function sessionCookieOptions(maxAge: number) {
  return {
    httpOnly: true,
    sameSite: 'lax' as const,
    secure: cookieSecure(),
    path: '/',
    maxAge,
  };
}
