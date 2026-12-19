import 'server-only';
import type { Category, PostCard, PostDetail, PostsListQuery, Tag } from '@/features/posts/types';
import type { PagedResponse } from '@/lib/gateway/types';
import { MOCK_CATEGORIES, MOCK_POSTS, MOCK_TAGS, toPostCard } from '@/mocks/blog-fixtures';

const DEFAULT_PAGE_SIZE = 4;

export async function getActiveCategories(): Promise<Category[]> {
  return MOCK_CATEGORIES.filter((category) => category.isActive);
}

export async function getAllTags(): Promise<Tag[]> {
  return [...MOCK_TAGS];
}

export async function getCategoryBySlug(slug: string): Promise<Category | null> {
  return MOCK_CATEGORIES.find((category) => category.slug === slug && category.isActive) ?? null;
}

export async function getTagBySlug(slug: string): Promise<Tag | null> {
  return MOCK_TAGS.find((tag) => tag.slug === slug) ?? null;
}

export async function getFeaturedPost(): Promise<PostCard | null> {
  const featured = MOCK_POSTS.find((post) => post.status === 'Published' && post.isFeatured);
  return featured ? toPostCard(featured) : null;
}

export async function getPublishedPosts(
  query: PostsListQuery = {},
): Promise<PagedResponse<PostCard>> {
  const page = Math.max(1, query.page ?? 1);
  const pageSize = Math.min(50, Math.max(1, query.pageSize ?? DEFAULT_PAGE_SIZE));
  const normalizedSearch = query.q?.trim().toLowerCase() ?? '';

  const filtered = MOCK_POSTS.filter((post) => {
    if (post.status !== 'Published') {
      return false;
    }
    if (query.category && post.category.slug !== query.category) {
      return false;
    }
    if (query.tag && !post.tags.some((tag) => tag.slug === query.tag)) {
      return false;
    }
    if (query.authorId && post.authorId !== query.authorId) {
      return false;
    }
    if (query.featured !== undefined && post.isFeatured !== query.featured) {
      return false;
    }
    if (normalizedSearch.length > 0) {
      const haystack = [
        post.title,
        post.summary,
        post.bodyMarkdown,
        post.category.name,
        ...post.tags.map((tag) => tag.name),
      ]
        .join(' ')
        .toLowerCase();
      if (!haystack.includes(normalizedSearch)) {
        return false;
      }
    }
    return true;
  });

  const sorted = [...filtered].sort((left, right) =>
    (right.publishedAt ?? right.createdAt).localeCompare(left.publishedAt ?? left.createdAt),
  );

  const start = (page - 1) * pageSize;
  const items = sorted.slice(start, start + pageSize).map(toPostCard);

  return {
    items,
    page,
    pageSize,
    totalCount: sorted.length,
  };
}

export async function getPublishedPostBySlug(slug: string): Promise<PostDetail | null> {
  return MOCK_POSTS.find((post) => post.slug === slug && post.status === 'Published') ?? null;
}

export async function getAllPublishedPostSlugs(): Promise<string[]> {
  return MOCK_POSTS.filter((post) => post.status === 'Published').map((post) => post.slug);
}
