import { headers } from 'next/headers';
import { identityAccountCenterUrl, identityRegisterUrl, userWebAbsoluteUrl } from '@/lib/auth/identity-links';
import { getSessionState } from '@/lib/auth/session';
import { getServerEnv } from '@/lib/config/env';
import type { Category } from '@/features/posts/types';
import { AccountMenu } from './account-menu';
import { MobileNavDrawer } from './mobile-nav-drawer';
import { SessionHydrator } from './session-hydrator';

export interface HeaderAccountActionsProps {
  categories: readonly Category[];
}

function identityLinks(pathname: string | null) {
  const env = getServerEnv();
  const returnUrl = userWebAbsoluteUrl(env.SITE_URL, pathname);
  return {
    registerUrl: identityRegisterUrl(env.IDENTITY_SERVER_PUBLIC_URL, returnUrl),
    accountCenterUrl: identityAccountCenterUrl(env.IDENTITY_SERVER_PUBLIC_URL, returnUrl),
  };
}

export async function HeaderAccountActions({ categories }: HeaderAccountActionsProps) {
  const [session, headerList] = await Promise.all([getSessionState(), headers()]);
  const { registerUrl, accountCenterUrl } = identityLinks(headerList.get('x-pathname'));

  return (
    <>
      <SessionHydrator session={session} />
      <AccountMenu
        registerUrl={registerUrl}
        accountCenterUrl={accountCenterUrl}
        isAuthenticated={session.isAuthenticated}
        user={session.user}
      />
      <MobileNavDrawer
        categories={categories}
        registerUrl={registerUrl}
        accountCenterUrl={accountCenterUrl}
        isAuthenticated={session.isAuthenticated}
        user={session.user}
      />
    </>
  );
}

export function HeaderAccountActionsFallback({ categories }: HeaderAccountActionsProps) {
  const env = getServerEnv();
  const registerUrl = `${env.IDENTITY_SERVER_PUBLIC_URL.replace(/\/$/, '')}/user/account/register`;
  const accountCenterUrl = `${env.IDENTITY_SERVER_PUBLIC_URL.replace(/\/$/, '')}/user/account/manage`;

  return (
    <>
      <AccountMenu
        registerUrl={registerUrl}
        accountCenterUrl={accountCenterUrl}
        isAuthenticated={false}
        user={null}
      />
      <MobileNavDrawer
        categories={categories}
        registerUrl={registerUrl}
        accountCenterUrl={accountCenterUrl}
        isAuthenticated={false}
        user={null}
      />
    </>
  );
}
