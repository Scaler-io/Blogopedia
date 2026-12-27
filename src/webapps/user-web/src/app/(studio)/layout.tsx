import Link from 'next/link';
import { Suspense, type ReactNode } from 'react';
import { SiteHeader } from '@/components/layout/site-header';
import { EmptyState } from '@/components/ui/empty-state';
import { requirePermission } from '@/lib/auth/permissions';
import { getServerEnv } from '@/lib/config/env';

async function StudioGate({ children }: { children: ReactNode }) {
  const access = await requirePermission('post:create', '/studio');
  const accountCenterUrl = `${getServerEnv().IDENTITY_SERVER_PUBLIC_URL.replace(/\/$/, '')}/user/account/manage`;

  return (
    <div className="bp-page">
      {access.allowed ? (
        <>
          <div className="bp-stack mb-5">
            <p className="bp-kicker">Author studio</p>
            <nav className="bp-manage-nav" aria-label="Author studio navigation">
              <Link href="/studio">Overview</Link>
              <Link href="/studio/posts">My drafts</Link>
              <Link href="/studio/posts/new">New draft</Link>
            </nav>
          </div>
          {children}
        </>
      ) : (
        <EmptyState
          icon="studio"
          kicker="Readers"
          title="Become an author to open the studio"
          description="Readers can browse and save articles. Author applications open from the Identity Server account center."
          actionLabel="Open account center"
          actionHref={accountCenterUrl}
        />
      )}
    </div>
  );
}

export default function StudioLayout({ children }: { children: ReactNode }) {
  return (
    <>
      <SiteHeader />
      <main className="bp-shell-main">
        <Suspense fallback={<div className="bp-page" />}>
          <StudioGate>{children}</StudioGate>
        </Suspense>
      </main>
    </>
  );
}
