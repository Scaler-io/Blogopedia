import type { MetadataRoute } from 'next';
import { getAllAuthors } from '@/features/authors/server/loaders';
import {
  getActiveCategories,
  getAllTags,
  getPublishedPosts,
} from '@/features/posts/server/loaders';
import { getSiteUrl } from '@/lib/seo/metadata';

export default async function sitemap(): Promise<MetadataRoute.Sitemap> {
  const [siteUrl, postsPage, categories, tags, authors] = await Promise.all([
    getSiteUrl(),
    getPublishedPosts({ page: 1, pageSize: 50 }),
    getActiveCategories(),
    getAllTags(),
    getAllAuthors(),
  ]);

  const absoluteUrl = (pathname: string) => `${siteUrl}${pathname}`;
  const latestPublishedDate = postsPage.items[0]?.publishedAt
    ? new Date(postsPage.items[0].publishedAt)
    : new Date('2026-12-12T15:00:00Z');

  return [
    {
      url: absoluteUrl('/'),
      lastModified: latestPublishedDate,
      changeFrequency: 'daily',
      priority: 1,
    },
    ...postsPage.items.map((post) => ({
      url: absoluteUrl(`/posts/${post.slug}`),
      lastModified: new Date(post.publishedAt),
      changeFrequency: 'weekly' as const,
      priority: 0.8,
    })),
    ...categories.map((category) => ({
      url: absoluteUrl(`/categories/${category.slug}`),
      lastModified: latestPublishedDate,
      changeFrequency: 'weekly' as const,
      priority: 0.7,
    })),
    ...tags.map((tag) => ({
      url: absoluteUrl(`/tags/${tag.slug}`),
      lastModified: latestPublishedDate,
      changeFrequency: 'weekly' as const,
      priority: 0.6,
    })),
    ...authors.map((author) => ({
      url: absoluteUrl(`/authors/${author.userId}`),
      lastModified: latestPublishedDate,
      changeFrequency: 'weekly' as const,
      priority: 0.6,
    })),
  ];
}
