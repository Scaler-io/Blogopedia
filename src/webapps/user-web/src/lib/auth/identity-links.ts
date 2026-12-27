import { sanitizeReturnUrl } from '@/lib/auth/return-url';

export function userWebAbsoluteUrl(siteUrl: string, pathname: string | null | undefined): string {
  const origin = siteUrl.replace(/\/$/, '');
  const path = sanitizeReturnUrl(pathname, '/');
  return `${origin}${path}`;
}

export function withIdentityReturnUrl(identityUrl: string, returnUrl: string): string {
  const url = new URL(identityUrl);
  url.searchParams.set('returnUrl', returnUrl);
  return url.toString();
}

export function identityRegisterUrl(identityBase: string, returnUrl: string): string {
  return withIdentityReturnUrl(`${identityBase.replace(/\/$/, '')}/user/account/register`, returnUrl);
}

export function identityAccountCenterUrl(identityBase: string, returnUrl: string): string {
  return withIdentityReturnUrl(`${identityBase.replace(/\/$/, '')}/user/account/manage`, returnUrl);
}
