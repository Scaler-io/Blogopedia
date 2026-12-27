import 'server-only';
import { headers } from 'next/headers';
import { redirect } from 'next/navigation';
import { sanitizeReturnUrl } from '@/lib/auth/return-url';
import { getCurrentSession } from '@/lib/auth/session';

async function currentReturnUrl(fallback: string): Promise<string> {
  const headerList = await headers();
  return sanitizeReturnUrl(headerList.get('x-pathname'), fallback);
}

export async function requireSession(returnUrl: string) {
  const session = await getCurrentSession();
  if (!session) {
    redirect(`/auth/login?returnUrl=${encodeURIComponent(await currentReturnUrl(returnUrl))}`);
  }
  return session;
}

export async function requirePermission(permission: string, returnUrl: string) {
  const session = await requireSession(returnUrl);
  if (!session.permissions.includes(permission)) {
    return { session, allowed: false as const };
  }
  return { session, allowed: true as const };
}

export function hasPermission(permissions: readonly string[], permission: string): boolean {
  return permissions.includes(permission);
}
