import { NextResponse } from 'next/server';
import * as client from 'openid-client';
import { LOGIN_COOKIE, LOGIN_COOKIE_MAX_AGE_SECONDS } from '@/lib/auth/constants';
import { sessionCookieOptions } from '@/lib/auth/cookies';
import { sealJson } from '@/lib/auth/crypto';
import { getOidcConfig, oidcScopes } from '@/lib/auth/oidc';
import { sanitizeReturnUrl } from '@/lib/auth/return-url';
import { getServerEnv } from '@/lib/config/env';

export async function GET(request: Request) {
  const url = new URL(request.url);
  const returnUrl = sanitizeReturnUrl(url.searchParams.get('returnUrl'));
  const env = getServerEnv();
  const config = await getOidcConfig();
  const codeVerifier = client.randomPKCECodeVerifier();
  const codeChallenge = await client.calculatePKCECodeChallenge(codeVerifier);
  const state = client.randomState();
  const nonce = client.randomNonce();
  const redirectUri = `${env.SITE_URL.replace(/\/$/, '')}/auth/callback`;

  const authorizationUrl = client.buildAuthorizationUrl(config, {
    redirect_uri: redirectUri,
    scope: oidcScopes(),
    code_challenge: codeChallenge,
    code_challenge_method: 'S256',
    state,
    nonce,
  });

  const sealed = await sealJson(
    { state, nonce, codeVerifier, returnUrl },
    LOGIN_COOKIE_MAX_AGE_SECONDS,
  );
  const response = NextResponse.redirect(authorizationUrl);
  response.cookies.set(LOGIN_COOKIE, sealed, sessionCookieOptions(LOGIN_COOKIE_MAX_AGE_SECONDS));
  return response;
}
