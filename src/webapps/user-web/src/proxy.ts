import { NextResponse, type NextRequest } from 'next/server';
import { SESSION_COOKIE } from '@/lib/auth/constants';
import { isProtectedPath, sanitizeReturnUrl } from '@/lib/auth/return-url';

// Next.js injects this bootstrap script into the prerendered shell without a nonce.
const NEXT_SHELL_BOOTSTRAP_HASH = "'sha256-7mu4H06fwDCjmnxxr/xNHyuQC6pLTHr4M2E4jXw5WZs='";

function originOf(value: string | undefined): string | null {
  if (!value) {
    return null;
  }

  try {
    return new URL(value).origin;
  } catch {
    return null;
  }
}

function contentSecurityPolicy(nonce: string): string {
  const identity = originOf(process.env.IDENTITY_SERVER_PUBLIC_URL);
  const blob = originOf(process.env.MEDIA_PUBLIC_BLOB_ENDPOINT);
  const imgSrc = ["'self' data: blob:", blob].filter(Boolean).join(' ');
  const connectSrc = ["'self'", identity, blob].filter(Boolean).join(' ');
  const formAction = identity ? `'self' ${identity}` : "'self'";

  return [
    "default-src 'self'",
    `script-src 'self' 'nonce-${nonce}' ${NEXT_SHELL_BOOTSTRAP_HASH}`,
    "style-src 'self' 'unsafe-inline'",
    `img-src ${imgSrc}`,
    "font-src 'self' data:",
    `connect-src ${connectSrc}`,
    "frame-ancestors 'none'",
    "base-uri 'self'",
    `form-action ${formAction}`,
  ].join('; ');
}

export function proxy(request: NextRequest) {
  const nonce = Buffer.from(crypto.randomUUID()).toString('base64');
  const { pathname, search } = request.nextUrl;
  const csp = contentSecurityPolicy(nonce);
  const requestHeaders = new Headers(request.headers);
  requestHeaders.set('x-nonce', nonce);
  requestHeaders.set('x-pathname', sanitizeReturnUrl(`${pathname}${search}`));
  requestHeaders.set('Content-Security-Policy', csp);

  if (isProtectedPath(pathname) && !request.cookies.get(SESSION_COOKIE)?.value) {
    const login = new URL('/auth/login', request.url);
    login.searchParams.set('returnUrl', sanitizeReturnUrl(`${pathname}${search}`));
    const redirect = NextResponse.redirect(login);
    redirect.headers.set('Content-Security-Policy', csp);
    return redirect;
  }

  const response = NextResponse.next({
    request: { headers: requestHeaders },
  });
  response.headers.set('Content-Security-Policy', csp);
  return response;
}

export const config = {
  matcher: ['/((?!_next/static|_next/image|favicon.ico|icon.svg|.*\\.(?:svg|png|jpg|jpeg|gif|webp)$).*)'],
};
