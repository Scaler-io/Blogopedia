import Link from 'next/link';
import type { PostCard as PostCardModel } from '@/features/posts/types';
import { formatPublishedDate } from '@/lib/format/date';
import chips from './chips.module.scss';
import styles from './post-card.module.scss';

export interface PostCardProps {
  post: PostCardModel;
  authorName: string;
  headingLevel?: 'h2' | 'h3';
}

export function PostCard({ post, authorName, headingLevel = 'h3' }: PostCardProps) {
  const Heading = headingLevel;

  return (
    <article className={styles.card}>
      <div className={styles.body}>
        <div className={styles.metaRow}>
          <Link href={`/categories/${post.category.slug}`} className={chips.category}>
            {post.category.name}
          </Link>
          <time dateTime={post.publishedAt} className={chips.meta}>
            {formatPublishedDate(post.publishedAt)}
          </time>
        </div>

        <Heading className={styles.title}>
          <Link href={`/posts/${post.slug}`} className={styles.titleLink}>
            {post.title}
          </Link>
        </Heading>
        <p className={styles.summary}>{post.summary}</p>
      </div>

      <footer className={styles.footer}>
        <span className={styles.byline}>
          By{' '}
          <Link href={`/authors/${post.authorId}`} className={styles.authorLink}>
            {authorName}
          </Link>
        </span>

        {post.tags.length > 0 ? (
          <ul className={styles.tagList} aria-label="Post tags">
            {post.tags.map((tag) => (
              <li key={tag.tagId}>
                <Link href={`/tags/${tag.slug}`} className={styles.tagLink}>
                  #{tag.name}
                </Link>
              </li>
            ))}
          </ul>
        ) : null}
      </footer>
    </article>
  );
}
