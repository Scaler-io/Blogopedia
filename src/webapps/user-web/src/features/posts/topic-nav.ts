import type { Route } from 'next';
import type { PillNavItem } from '@/components/ui/pill-nav';
import type { Category } from './types';

export function buildTopicNavItems(
  categories: readonly Category[],
  activeSlug: string | null,
): PillNavItem[] {
  return [
    { href: '/', label: 'All topics', active: activeSlug === null },
    ...categories.map((category) => ({
      href: `/categories/${category.slug}` as Route,
      label: category.name,
      active: category.slug === activeSlug,
    })),
  ];
}
