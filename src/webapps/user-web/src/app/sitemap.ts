import type { MetadataRoute } from 'next';
import { connection } from 'next/server';
import { getAllAuthors } from '@/features/authors/server/loaders';
import {
  getActiveCategories,
  getAllTags,
  getPublishedPosts,
} from '@/features/posts/server/loaders';
import { buildAbsoluteUrl } from '@/lib/seo/metadata';

export default async function sitemap(): Promise<MetadataRoute.Sitemap> {
  await connection();

  const [postsPage, categories, tags, authors] = await Promise.all([
    getPublishedPosts({ page: 1, pageSize: 50 }),
    getActiveCategories(),
    getAllTags(),
    getAllAuthors(),
  ]);

  const latestPublishedDate = postsPage.items[0]?.publishedAt
    ? new Date(postsPage.items[0].publishedAt)
    : new Date('2026-12-12T15:00:00Z');

  return [
    {
      url: buildAbsoluteUrl('/'),
      lastModified: latestPublishedDate,
      changeFrequency: 'daily',
      priority: 1,
    },
    ...postsPage.items.map((post) => ({
      url: buildAbsoluteUrl(`/posts/${post.slug}`),
      lastModified: new Date(post.publishedAt),
      changeFrequency: 'weekly' as const,
      priority: 0.8,
    })),
    ...categories.map((category) => ({
      url: buildAbsoluteUrl(`/categories/${category.slug}`),
      lastModified: latestPublishedDate,
      changeFrequency: 'weekly' as const,
      priority: 0.7,
    })),
    ...tags.map((tag) => ({
      url: buildAbsoluteUrl(`/tags/${tag.slug}`),
      lastModified: latestPublishedDate,
      changeFrequency: 'weekly' as const,
      priority: 0.6,
    })),
    ...authors.map((author) => ({
      url: buildAbsoluteUrl(`/authors/${author.userId}`),
      lastModified: latestPublishedDate,
      changeFrequency: 'weekly' as const,
      priority: 0.6,
    })),
  ];
}
