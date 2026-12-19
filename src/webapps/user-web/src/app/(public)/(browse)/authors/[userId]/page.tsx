import type { Metadata } from 'next';
import { notFound } from 'next/navigation';
import { BpIcon } from '@/components/icons/bp-icon';
import feed from '@/components/layout/feed-page.module.scss';
import { EmptyState } from '@/components/ui/empty-state';
import { PostGrid } from '@/components/ui/post-grid';
import { getAllAuthors, getAuthorById } from '@/features/authors/server/loaders';
import { getPublishedPosts } from '@/features/posts/server/loaders';
import { buildPageMetadata } from '@/lib/seo/metadata';
import styles from './author-page.module.scss';

export async function generateStaticParams(): Promise<{ userId: string }[]> {
  const authors = await getAllAuthors();
  return authors.map((author) => ({ userId: author.userId }));
}

export async function generateMetadata({
  params,
}: {
  params: Promise<{ userId: string }>;
}): Promise<Metadata> {
  const { userId } = await params;
  const author = await getAuthorById(userId);

  if (!author) {
    return buildPageMetadata({
      title: 'Author not found',
      description: 'The requested author profile could not be found.',
      canonicalPath: `/authors/${userId}`,
      noIndex: true,
    });
  }

  return buildPageMetadata({
    title: author.displayName,
    description: author.bio,
    canonicalPath: `/authors/${author.userId}`,
    openGraphType: 'profile',
  });
}

export default async function AuthorPage({ params }: { params: Promise<{ userId: string }> }) {
  const { userId } = await params;
  const [author, postsPage] = await Promise.all([
    getAuthorById(userId),
    getPublishedPosts({ authorId: userId, page: 1, pageSize: 20 }),
  ]);

  if (!author) {
    notFound();
  }

  const authorsMap = new Map([[author.userId, author]]);

  return (
    <div className={`bp-page ${feed.page}`}>
      <section className={styles.profileCard}>
        <div className={styles.avatarRow}>
          <span className={styles.avatar} aria-hidden="true">
            <BpIcon name="user" size={24} />
          </span>
          <div className={styles.identity}>
            <p className={styles.kicker}>Author</p>
            <h1 className={styles.name}>{author.displayName}</h1>
            <p className={styles.headline}>{author.headline}</p>
          </div>
        </div>
        <p className={styles.bio}>{author.bio}</p>
      </section>

      <section className={feed.section} aria-labelledby="author-posts-heading">
        <h2 id="author-posts-heading" className={feed.sectionTitle}>
          Published articles ({postsPage.totalCount})
        </h2>

        {postsPage.items.length === 0 ? (
          <EmptyState
            icon="studio"
            title="No published articles yet"
            description="Articles by this author will appear here once published."
          />
        ) : (
          <PostGrid posts={postsPage.items} authorsMap={authorsMap} />
        )}
      </section>
    </div>
  );
}
