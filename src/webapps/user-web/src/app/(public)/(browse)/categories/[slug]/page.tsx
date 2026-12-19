import type { Metadata } from 'next';
import { notFound } from 'next/navigation';
import { Suspense } from 'react';
import feed from '@/components/layout/feed-page.module.scss';
import { PageIntro } from '@/components/layout/page-intro';
import { EmptyState } from '@/components/ui/empty-state';
import { Pagination } from '@/components/ui/pagination';
import { PillNav } from '@/components/ui/pill-nav';
import { PostGrid } from '@/components/ui/post-grid';
import { getAuthorsMap } from '@/features/authors/server/loaders';
import { buildTopicNavItems } from '@/features/posts/topic-nav';
import {
  getActiveCategories,
  getCategoryBySlug,
  getPublishedPosts,
} from '@/features/posts/server/loaders';
import { buildPageMetadata } from '@/lib/seo/metadata';

export async function generateStaticParams(): Promise<{ slug: string }[]> {
  const categories = await getActiveCategories();
  return categories.map((category) => ({ slug: category.slug }));
}

export async function generateMetadata({
  params,
}: {
  params: Promise<{ slug: string }>;
}): Promise<Metadata> {
  const { slug } = await params;
  const category = await getCategoryBySlug(slug);

  if (!category) {
    return buildPageMetadata({
      title: 'Category not found',
      description: 'The requested category could not be found.',
      canonicalPath: `/categories/${slug}`,
      noIndex: true,
    });
  }

  return buildPageMetadata({
    title: category.name,
    description: category.description,
    canonicalPath: `/categories/${category.slug}`,
  });
}

function parsePageParam(rawPage: string | string[] | undefined): number {
  const value = Array.isArray(rawPage) ? rawPage[0] : rawPage;
  const parsed = Number.parseInt(value ?? '1', 10);
  return Number.isFinite(parsed) && parsed > 0 ? parsed : 1;
}

async function CategoryPostsList({
  categorySlug,
  searchParams,
}: {
  categorySlug: string;
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const resolvedSearchParams = await searchParams;
  const page = parsePageParam(resolvedSearchParams.page);

  const [postsPage, authorsMap] = await Promise.all([
    getPublishedPosts({ category: categorySlug, page, pageSize: 4 }),
    getAuthorsMap(),
  ]);

  if (postsPage.items.length === 0) {
    return (
      <EmptyState
        icon="studio"
        kicker="Empty category"
        title="No published articles in this category yet"
        description="Browse another topic or return to the main editorial feed."
        actionLabel="Browse all topics"
        actionHref="/"
      />
    );
  }

  return (
    <>
      <PostGrid posts={postsPage.items} authorsMap={authorsMap} headingLevel="h2" />
      <Pagination
        basePath={`/categories/${categorySlug}`}
        page={postsPage.page}
        pageSize={postsPage.pageSize}
        totalCount={postsPage.totalCount}
      />
    </>
  );
}

export default async function CategoryPage({
  params,
  searchParams,
}: {
  params: Promise<{ slug: string }>;
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const { slug } = await params;
  const [category, categories] = await Promise.all([
    getCategoryBySlug(slug),
    getActiveCategories(),
  ]);

  if (!category) {
    notFound();
  }

  return (
    <div className={`bp-page ${feed.page}`}>
      <PageIntro kicker="Category" title={category.name} lead={category.description}>
        <PillNav label="Browse topics" items={buildTopicNavItems(categories, category.slug)} />
      </PageIntro>

      <section className={feed.section} aria-label={`${category.name} articles`}>
        <Suspense fallback={<p className={feed.loading}>Loading category articles…</p>}>
          <CategoryPostsList categorySlug={category.slug} searchParams={searchParams} />
        </Suspense>
      </section>
    </div>
  );
}
