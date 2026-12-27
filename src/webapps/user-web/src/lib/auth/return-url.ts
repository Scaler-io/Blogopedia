const MAX_RETURN_URL_LENGTH = 2048;

export function sanitizeReturnUrl(value: string | null | undefined, fallback = '/'): string {
  if (!value || value.length > MAX_RETURN_URL_LENGTH) {
    return fallback;
  }

  if (!value.startsWith('/') || value.startsWith('//') || value.includes('\\')) {
    return fallback;
  }

  try {
    const parsed = new URL(value, 'http://user-web.local');
    if (parsed.origin !== 'http://user-web.local') {
      return fallback;
    }
    return `${parsed.pathname}${parsed.search}${parsed.hash}`;
  } catch {
    return fallback;
  }
}

export function isProtectedPath(pathname: string): boolean {
  return (
    pathname === '/me' ||
    pathname.startsWith('/me/') ||
    pathname === '/notifications' ||
    pathname.startsWith('/notifications/') ||
    pathname === '/studio' ||
    pathname.startsWith('/studio/')
  );
}
