import type { Route } from 'next';
import type { ReactNode } from 'react';
import { SiteHeader } from '@/components/layout/site-header';
import { getPublishedPostBySlug } from '@/features/posts/server/loaders';

export default async function PostLayout({
  children,
  params,
}: {
  children: ReactNode;
  params: Promise<{ slug: string }>;
}) {
  const { slug } = await params;
  const post = await getPublishedPostBySlug(slug);

  return (
    <>
      <SiteHeader
        activeHref={post ? (`/categories/${post.category.slug}` as Route) : undefined}
        mobileContext={
          post ? { backHref: '/', backLabel: 'All articles', badge: post.category.name } : undefined
        }
      />
      <main className="bp-shell-main">{children}</main>
    </>
  );
}
