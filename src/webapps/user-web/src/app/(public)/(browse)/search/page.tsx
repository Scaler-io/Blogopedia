import type { Metadata } from 'next';
import { Suspense } from 'react';
import { BpIcon } from '@/components/icons/bp-icon';
import feed from '@/components/layout/feed-page.module.scss';
import { PageIntro } from '@/components/layout/page-intro';
import { EmptyState } from '@/components/ui/empty-state';
import { Pagination } from '@/components/ui/pagination';
import { PostGrid } from '@/components/ui/post-grid';
import { getAuthorsMap } from '@/features/authors/server/loaders';
import { getPublishedPosts } from '@/features/posts/server/loaders';
import { buildPageMetadata } from '@/lib/seo/metadata';
import styles from './search-page.module.scss';

export async function generateMetadata(): Promise<Metadata> {
  return buildPageMetadata({
    title: 'Search',
    description: 'Search published articles across Blogopedia.',
    canonicalPath: '/search',
    noIndex: true,
  });
}

function firstValue(value: string | string[] | undefined): string {
  return (Array.isArray(value) ? value[0] : value)?.trim() ?? '';
}

function parsePageParam(rawPage: string | string[] | undefined): number {
  const parsed = Number.parseInt(firstValue(rawPage) || '1', 10);
  return Number.isFinite(parsed) && parsed > 0 ? parsed : 1;
}

async function SearchWorkspace({
  searchParams,
}: {
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const resolved = await searchParams;
  const query = firstValue(resolved.q);
  const page = parsePageParam(resolved.page);

  const [postsPage, authorsMap] = await Promise.all([
    getPublishedPosts({ q: query || undefined, page, pageSize: 4 }),
    getAuthorsMap(),
  ]);

  return (
    <>
      <form method="get" action="/search" className={`bp-card ${styles.searchForm}`} role="search">
        <div className={`bp-field ${styles.fieldNoMargin}`}>
          <label htmlFor="search-q">Search published articles</label>
          <input
            id="search-q"
            name="q"
            type="search"
            defaultValue={query}
            placeholder="Search by title, topic, or tag (e.g., OIDC, YARP, Redux)…"
            className="bp-input"
          />
        </div>
        <button type="submit" className="bp-button">
          <BpIcon name="search" size={16} />
          Search
        </button>
      </form>

      <p className={styles.resultSummary}>
        {query
          ? `Found ${postsPage.totalCount} ${postsPage.totalCount === 1 ? 'article' : 'articles'} matching "${query}"`
          : `Showing ${postsPage.totalCount} published articles`}
      </p>

      {postsPage.items.length === 0 ? (
        <EmptyState
          icon="search"
          kicker="No matches"
          title="No published articles matched your search"
          description="Try a broader keyword or browse all published topics from the home feed."
          actionLabel="Clear search"
          actionHref="/search"
        />
      ) : (
        <>
          <PostGrid posts={postsPage.items} authorsMap={authorsMap} headingLevel="h2" />
          <Pagination
            basePath="/search"
            page={postsPage.page}
            pageSize={postsPage.pageSize}
            totalCount={postsPage.totalCount}
            extraQuery={query ? { q: query } : undefined}
          />
        </>
      )}
    </>
  );
}

export default function SearchPage({
  searchParams,
}: {
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  return (
    <div className={`bp-page ${feed.page}`}>
      <PageIntro
        kicker="Archive search"
        title="Search Blogopedia"
        lead="Filter articles across titles, summaries, categories, and tags."
      />

      <section className={feed.section} aria-label="Search results">
        <Suspense fallback={<p className={feed.loading}>Loading search results…</p>}>
          <SearchWorkspace searchParams={searchParams} />
        </Suspense>
      </section>
    </div>
  );
}
