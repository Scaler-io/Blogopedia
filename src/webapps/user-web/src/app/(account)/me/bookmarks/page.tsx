import type { Metadata } from 'next';
import { EmptyState } from '@/components/ui/empty-state';
import { buildPageMetadata } from '@/lib/seo/metadata';

export async function generateMetadata(): Promise<Metadata> {
  return buildPageMetadata({
    title: 'Saved bookmarks',
    description: 'Your saved Blogopedia articles.',
    canonicalPath: '/me/bookmarks',
    noIndex: true,
  });
}

export default function BookmarksPage() {
  return (
    <div className="bp-page">
      <header className="bp-stack mb-5">
        <p className="bp-kicker">Member library</p>
        <h1>Saved bookmarks</h1>
        <p className="bp-muted">
          Keep articles handy to revisit later. Sign-in protection lands in feature F03 and live
          bookmarks connect in feature F13.
        </p>
      </header>

      <EmptyState
        icon="bookmark"
        kicker="No saved articles"
        title="Your reading list is empty"
        description="Explore published articles on the home feed and save stories you want to return to."
        actionLabel="Explore articles"
        actionHref="/"
      />
    </div>
  );
}
