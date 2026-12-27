import { NextResponse } from 'next/server';
import * as client from 'openid-client';
import { SESSION_COOKIE } from '@/lib/auth/constants';
import { sessionCookieOptions } from '@/lib/auth/cookies';
import { getOidcConfig } from '@/lib/auth/oidc';
import { isTrustedOrigin } from '@/lib/auth/origin';
import { clearCurrentSession } from '@/lib/auth/session';
import { getServerEnv } from '@/lib/config/env';
import { getLogger } from '@/lib/observability/logger';

async function logout(request: Request) {
  if (request.method !== 'GET' && !isTrustedOrigin(request)) {
    return NextResponse.json({ message: 'Invalid origin.' }, { status: 403 });
  }

  const env = getServerEnv();
  const site = env.SITE_URL.replace(/\/$/, '');
  const session = await clearCurrentSession();

  if (session?.refreshToken) {
    try {
      const config = await getOidcConfig();
      await client.tokenRevocation(config, session.refreshToken);
    } catch (error) {
      getLogger().warn({ err: error }, 'User web refresh token revocation failed');
    }
  }

  let redirectTo = `${site}/`;
  if (session?.idToken) {
    try {
      const config = await getOidcConfig();
      redirectTo = client
        .buildEndSessionUrl(config, {
          id_token_hint: session.idToken,
          post_logout_redirect_uri: site,
        })
        .href;
    } catch (error) {
      getLogger().warn({ err: error }, 'User web end-session URL could not be built');
    }
  }

  const response = NextResponse.redirect(redirectTo, 303);
  response.cookies.set(SESSION_COOKIE, '', { ...sessionCookieOptions(0), maxAge: 0 });
  return response;
}

export async function GET(request: Request) {
  return logout(request);
}

export async function POST(request: Request) {
  return logout(request);
}
