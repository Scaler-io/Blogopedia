import { Suspense, type ReactNode } from 'react';
import { SiteHeader } from '@/components/layout/site-header';
import { requireSession } from '@/lib/auth/permissions';

async function AccountGate({ children }: { children: ReactNode }) {
  await requireSession('/');
  return children;
}

export default function AccountLayout({ children }: { children: ReactNode }) {
  return (
    <>
      <SiteHeader />
      <main className="bp-shell-main">
        <Suspense fallback={<div className="bp-page" />}>
          <AccountGate>{children}</AccountGate>
        </Suspense>
      </main>
    </>
  );
}
