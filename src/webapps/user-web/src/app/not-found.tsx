import { SiteHeader } from '@/components/layout/site-header';
import { EmptyState } from '@/components/ui/empty-state';

export default function NotFound() {
  return (
    <>
      <SiteHeader />
      <main className="bp-shell-main">
        <div className="bp-page">
          <EmptyState
            icon="search"
            kicker="404 · Not found"
            title="We could not find that page"
            description="The article, category, tag, or author profile you requested may have moved or has not been published yet."
            actionLabel="Back to home feed"
            actionHref="/"
          />
        </div>
      </main>
    </>
  );
}
