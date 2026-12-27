import { getServerEnv } from '@/lib/config/env';

export function isTrustedOrigin(request: Request): boolean {
  const origin = request.headers.get('origin');
  if (!origin) {
    return request.method === 'GET' || request.method === 'HEAD';
  }

  try {
    return new URL(origin).origin === new URL(getServerEnv().SITE_URL).origin;
  } catch {
    return false;
  }
}
