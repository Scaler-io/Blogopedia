import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { FeaturedPostCard } from '@/components/ui/featured-post-card';
import { PostCard } from '@/components/ui/post-card';
import { MOCK_POSTS, toPostCard } from '@/mocks/blog-fixtures';

function firstCard() {
  const firstPost = MOCK_POSTS[0];
  if (!firstPost) {
    throw new Error('Expected at least one mock post');
  }
  return toPostCard(firstPost);
}

describe('PostCard', () => {
  it('renders article title, category badge, author link, and tag links', () => {
    const card = firstCard();

    render(<PostCard post={card} authorName="Claire Bennett" />);

    const titleLink = screen.getByRole('link', { name: card.title });
    expect(titleLink).toHaveAttribute('href', `/posts/${card.slug}`);
    expect(screen.getByRole('heading', { level: 3, name: card.title })).toBeInTheDocument();

    const categoryLink = screen.getByRole('link', { name: card.category.name });
    expect(categoryLink).toHaveAttribute('href', `/categories/${card.category.slug}`);

    const authorLink = screen.getByRole('link', { name: 'Claire Bennett' });
    expect(authorLink).toHaveAttribute('href', `/authors/${card.authorId}`);

    for (const tag of card.tags) {
      const tagLink = screen.getByRole('link', { name: `#${tag.name}` });
      expect(tagLink).toHaveAttribute('href', `/tags/${tag.slug}`);
    }
  });

  it('uses the requested heading level on pages without a section heading', () => {
    const card = firstCard();

    render(<PostCard post={card} authorName="Claire Bennett" headingLevel="h2" />);

    expect(screen.getByRole('heading', { level: 2, name: card.title })).toBeInTheDocument();
  });
});

describe('FeaturedPostCard', () => {
  it('marks the essay as featured and draws a cover from its tags', () => {
    const card = firstCard();

    render(<FeaturedPostCard post={card} authorName="Claire Bennett" />);

    expect(screen.getByText('Featured')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: card.title })).toHaveAttribute(
      'href',
      `/posts/${card.slug}`,
    );
    expect(
      screen.getByRole('img', { name: new RegExp(`^${card.category.name} cover`) }),
    ).toBeInTheDocument();
  });
});
