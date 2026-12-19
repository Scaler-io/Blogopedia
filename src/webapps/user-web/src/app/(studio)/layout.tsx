import Link from 'next/link';
import type { ReactNode } from 'react';
import { SiteHeader } from '@/components/layout/site-header';

export default function StudioLayout({ children }: { children: ReactNode }) {
  return (
    <>
      <SiteHeader />
      <main className="bp-shell-main">
        <div className="bp-page">
          <div className="bp-stack mb-5">
            <p className="bp-kicker">Author studio</p>
            <nav className="bp-manage-nav" aria-label="Author studio navigation">
              <Link href="/studio">Overview</Link>
              <Link href="/studio/posts">My drafts</Link>
              <Link href="/studio/posts/new">New draft</Link>
            </nav>
          </div>
          {children}
        </div>
      </main>
    </>
  );
}
