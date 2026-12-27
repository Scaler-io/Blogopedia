import { getSessionState } from '@/lib/auth/session';
import type { Category } from '@/features/posts/types';
import { AccountMenu } from './account-menu';
import { MobileNavDrawer } from './mobile-nav-drawer';
import { SessionHydrator } from './session-hydrator';

export interface HeaderAccountActionsProps {
  categories: readonly Category[];
  registerUrl: string;
  accountCenterUrl: string;
}

export async function HeaderAccountActions({
  categories,
  registerUrl,
  accountCenterUrl,
}: HeaderAccountActionsProps) {
  const session = await getSessionState();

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

export function HeaderAccountActionsFallback({
  categories,
  registerUrl,
  accountCenterUrl,
}: HeaderAccountActionsProps) {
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
