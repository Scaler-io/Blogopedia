import { describe, expect, it } from 'vitest';
import {
  getActiveCategories,
  getCategoryBySlug,
  getFeaturedPost,
  getPublishedPostBySlug,
  getPublishedPosts,
  getTagBySlug,
} from '@/features/posts/server/loaders';

describe('posts server loaders', () => {
  it('returns active categories and resolves known category and tag slugs', async () => {
    const categories = await getActiveCategories();
    expect(categories.length).toBeGreaterThan(0);

    const security = await getCategoryBySlug('platform-security');
    expect(security?.name).toBe('Platform Security');
    expect(await getCategoryBySlug('non-existent-category')).toBeNull();

    const oidcTag = await getTagBySlug('oidc');
    expect(oidcTag?.name).toBe('OIDC');
    expect(await getTagBySlug('missing-tag')).toBeNull();
  });

  it('paginates and filters published posts by category, tag, author, and search query', async () => {
    const pageOne = await getPublishedPosts({ page: 1, pageSize: 3 });
    expect(pageOne.items).toHaveLength(3);
    expect(pageOne.totalCount).toBeGreaterThan(3);

    const filteredByCategory = await getPublishedPosts({ category: 'platform-security' });
    expect(filteredByCategory.items.length).toBeGreaterThan(0);
    for (const post of filteredByCategory.items) {
      expect(post.category.slug).toBe('platform-security');
    }

    const filteredByTag = await getPublishedPosts({ tag: 'yarp' });
    expect(filteredByTag.items.length).toBeGreaterThan(0);
    for (const post of filteredByTag.items) {
      expect(post.tags.some((tag) => tag.slug === 'yarp')).toBe(true);
    }

    const searched = await getPublishedPosts({ q: 'Elasticsearch' });
    expect(searched.totalCount).toBe(1);
    expect(searched.items[0]?.slug).toBe(
      'indexing-published-posts-into-elasticsearch-with-workers',
    );
  });

  it('loads featured post and post detail by slug', async () => {
    const featured = await getFeaturedPost();
    expect(featured).not.toBeNull();
    expect(featured?.isFeatured).toBe(true);

    const detail = await getPublishedPostBySlug('keeping-tokens-off-the-browser-with-a-nextjs-bff');
    expect(detail?.status).toBe('Published');
    expect(await getPublishedPostBySlug('unknown-post-slug')).toBeNull();
  });
});
