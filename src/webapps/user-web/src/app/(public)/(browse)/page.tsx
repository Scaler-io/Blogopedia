import type { Metadata } from 'next';
import Link from 'next/link';
import { Suspense } from 'react';
import { BpIcon } from '@/components/icons/bp-icon';
import feed from '@/components/layout/feed-page.module.scss';
import { PageIntro } from '@/components/layout/page-intro';
import { EmptyState } from '@/components/ui/empty-state';
import { FeaturedPostCard } from '@/components/ui/featured-post-card';
import { Pagination } from '@/components/ui/pagination';
import { PillNav } from '@/components/ui/pill-nav';
import { PostGrid } from '@/components/ui/post-grid';
import { getAuthorsMap } from '@/features/authors/server/loaders';
import { buildTopicNavItems } from '@/features/posts/topic-nav';
import {
  getActiveCategories,
  getFeaturedPost,
  getPublishedPosts,
} from '@/features/posts/server/loaders';
import { buildPageMetadata, DEFAULT_DESCRIPTION } from '@/lib/seo/metadata';

export async function generateMetadata(): Promise<Metadata> {
  return buildPageMetadata({
    title: 'Home',
    description: DEFAULT_DESCRIPTION,
    canonicalPath: '/',
  });
}

function parsePageParam(rawPage: string | string[] | undefined): number {
  const value = Array.isArray(rawPage) ? rawPage[0] : rawPage;
  const parsed = Number.parseInt(value ?? '1', 10);
  return Number.isFinite(parsed) && parsed > 0 ? parsed : 1;
}

async function HomeFeedResults({
  searchParams,
}: {
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const resolvedSearchParams = await searchParams;
  const page = parsePageParam(resolvedSearchParams.page);

  const [postsPage, authorsMap] = await Promise.all([
    getPublishedPosts({ featured: false, page, pageSize: 4 }),
    getAuthorsMap(),
  ]);

  if (postsPage.items.length === 0) {
    return (
      <EmptyState
        icon="studio"
        kicker="No articles on this page"
        title="No published articles match this page"
        description="Return to the first page to browse the latest stories from Blogopedia authors."
        actionLabel="First page"
        actionHref="/"
      />
    );
  }

  return (
    <>
      <PostGrid posts={postsPage.items} authorsMap={authorsMap} />
      <Pagination
        basePath="/"
        page={postsPage.page}
        pageSize={postsPage.pageSize}
        totalCount={postsPage.totalCount}
      />
    </>
  );
}

export default async function HomePage({
  searchParams,
}: {
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const [featuredPost, categories, authorsMap] = await Promise.all([
    getFeaturedPost(),
    getActiveCategories(),
    getAuthorsMap(),
  ]);

  return (
    <div className={`bp-page ${feed.page}`}>
      <PageIntro
        kicker="Editorial engineering journal"
        title="Practical architecture, security, and frontend craft"
        lead="Read long-form engineering articles reviewed and published by the Blogopedia editorial team."
      >
        <PillNav label="Browse topics" items={buildTopicNavItems(categories, null)} />
      </PageIntro>

      {featuredPost ? (
        <section className={feed.section} aria-labelledby="featured-heading">
          <h2 id="featured-heading" className={feed.sectionTitle}>
            Featured essay
          </h2>
          <FeaturedPostCard
            post={featuredPost}
            authorName={authorsMap.get(featuredPost.authorId)?.displayName ?? featuredPost.authorId}
          />
        </section>
      ) : null}

      <section className={feed.section} aria-labelledby="latest-heading">
        <div className={feed.sectionHead}>
          <h2 id="latest-heading" className={feed.sectionTitle}>
            Latest published posts
          </h2>
          <Link href="/search" className={feed.sectionLink}>
            Search archive
            <BpIcon name="arrow-right" size={16} />
          </Link>
        </div>

        <Suspense fallback={<p className={feed.loading}>Loading latest articles…</p>}>
          <HomeFeedResults searchParams={searchParams} />
        </Suspense>
      </section>
    </div>
  );
}
