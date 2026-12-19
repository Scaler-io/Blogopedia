import type { Metadata, Route } from 'next';
import { notFound } from 'next/navigation';
import { Suspense } from 'react';
import feed from '@/components/layout/feed-page.module.scss';
import { PageIntro } from '@/components/layout/page-intro';
import { EmptyState } from '@/components/ui/empty-state';
import { Pagination } from '@/components/ui/pagination';
import { PillNav } from '@/components/ui/pill-nav';
import { PostGrid } from '@/components/ui/post-grid';
import { getAuthorsMap } from '@/features/authors/server/loaders';
import { getAllTags, getPublishedPosts, getTagBySlug } from '@/features/posts/server/loaders';
import { buildPageMetadata } from '@/lib/seo/metadata';

export async function generateStaticParams(): Promise<{ slug: string }[]> {
  const tags = await getAllTags();
  return tags.map((tag) => ({ slug: tag.slug }));
}

export async function generateMetadata({
  params,
}: {
  params: Promise<{ slug: string }>;
}): Promise<Metadata> {
  const { slug } = await params;
  const tag = await getTagBySlug(slug);

  if (!tag) {
    return buildPageMetadata({
      title: 'Tag not found',
      description: 'The requested tag could not be found.',
      canonicalPath: `/tags/${slug}`,
      noIndex: true,
    });
  }

  return buildPageMetadata({
    title: `#${tag.name}`,
    description: `Published Blogopedia articles tagged with ${tag.name}.`,
    canonicalPath: `/tags/${tag.slug}`,
  });
}

function parsePageParam(rawPage: string | string[] | undefined): number {
  const value = Array.isArray(rawPage) ? rawPage[0] : rawPage;
  const parsed = Number.parseInt(value ?? '1', 10);
  return Number.isFinite(parsed) && parsed > 0 ? parsed : 1;
}

async function TagPostsList({
  tagSlug,
  searchParams,
}: {
  tagSlug: string;
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const resolvedSearchParams = await searchParams;
  const page = parsePageParam(resolvedSearchParams.page);

  const [postsPage, authorsMap] = await Promise.all([
    getPublishedPosts({ tag: tagSlug, page, pageSize: 4 }),
    getAuthorsMap(),
  ]);

  if (postsPage.items.length === 0) {
    return (
      <EmptyState
        icon="tag"
        kicker="Empty tag"
        title="No published articles carry this tag yet"
        description="Explore another tag or return to the home feed."
        actionLabel="Return home"
        actionHref="/"
      />
    );
  }

  return (
    <>
      <PostGrid posts={postsPage.items} authorsMap={authorsMap} headingLevel="h2" />
      <Pagination
        basePath={`/tags/${tagSlug}`}
        page={postsPage.page}
        pageSize={postsPage.pageSize}
        totalCount={postsPage.totalCount}
      />
    </>
  );
}

export default async function TagPage({
  params,
  searchParams,
}: {
  params: Promise<{ slug: string }>;
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const { slug } = await params;
  const [tag, allTags] = await Promise.all([getTagBySlug(slug), getAllTags()]);

  if (!tag) {
    notFound();
  }

  const tagItems = allTags.map((item) => ({
    href: `/tags/${item.slug}` as Route,
    label: `#${item.name}`,
    active: item.slug === tag.slug,
  }));

  return (
    <div className={`bp-page ${feed.page}`}>
      <PageIntro
        kicker="Tag archive"
        title={`#${tag.name}`}
        lead={`Articles tagged with ${tag.name} across Blogopedia.`}
      >
        <PillNav label="All tags" items={tagItems} />
      </PageIntro>

      <section className={feed.section} aria-label={`Articles tagged ${tag.name}`}>
        <Suspense fallback={<p className={feed.loading}>Loading tagged articles…</p>}>
          <TagPostsList tagSlug={tag.slug} searchParams={searchParams} />
        </Suspense>
      </section>
    </div>
  );
}
