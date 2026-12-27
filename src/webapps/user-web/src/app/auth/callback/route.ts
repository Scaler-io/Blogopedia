import { cookies } from 'next/headers';
import { NextResponse } from 'next/server';
import * as client from 'openid-client';
import { LOGIN_COOKIE, SESSION_COOKIE, SESSION_TTL_SECONDS } from '@/lib/auth/constants';
import { sessionCookieOptions } from '@/lib/auth/cookies';
import { unsealJson } from '@/lib/auth/crypto';
import { getOidcConfig } from '@/lib/auth/oidc';
import { sanitizeReturnUrl } from '@/lib/auth/return-url';
import { persistNewSession, sessionFromTokens } from '@/lib/auth/session';
import { getServerEnv } from '@/lib/config/env';
import { getLogger } from '@/lib/observability/logger';

interface LoginState extends Record<string, unknown> {
  state: string;
  nonce: string;
  codeVerifier: string;
  returnUrl: string;
}

export async function GET(request: Request) {
  const env = getServerEnv();
  const site = env.SITE_URL.replace(/\/$/, '');
  const loginCookie = (await cookies()).get(LOGIN_COOKIE)?.value;

  if (!loginCookie) {
    return NextResponse.redirect(`${site}/auth/login`);
  }

  const loginState = await unsealJson<LoginState>(loginCookie);
  if (!loginState) {
    return NextResponse.redirect(`${site}/auth/login`);
  }

  try {
    const config = await getOidcConfig();
    const currentUrl = new URL(request.url);
    const publicCallback = new URL(`${site}/auth/callback`);
    publicCallback.search = currentUrl.search;

    const tokens = await client.authorizationCodeGrant(config, publicCallback, {
      pkceCodeVerifier: loginState.codeVerifier,
      expectedState: loginState.state,
      expectedNonce: loginState.nonce,
      idTokenExpected: true,
    });

    const session = sessionFromTokens(tokens);
    if (session.user.sub.length === 0) {
      throw new Error('ID token did not include a subject.');
    }

    const sessionId = await persistNewSession(session);
    const returnUrl = sanitizeReturnUrl(loginState.returnUrl);
    const response = NextResponse.redirect(`${site}${returnUrl}`);
    response.cookies.set(SESSION_COOKIE, sessionId, sessionCookieOptions(SESSION_TTL_SECONDS));
    response.cookies.set(LOGIN_COOKIE, '', { ...sessionCookieOptions(0), maxAge: 0 });
    return response;
  } catch (error) {
    getLogger().warn({ err: error }, 'User web OIDC callback failed');
    const returnUrl = sanitizeReturnUrl(loginState.returnUrl);
    const loginPath =
      returnUrl === '/'
        ? '/auth/login'
        : `/auth/login?returnUrl=${encodeURIComponent(returnUrl)}`;
    const response = NextResponse.redirect(`${site}${loginPath}`);
    response.cookies.set(LOGIN_COOKIE, '', { ...sessionCookieOptions(0), maxAge: 0 });
    return response;
  }
}
