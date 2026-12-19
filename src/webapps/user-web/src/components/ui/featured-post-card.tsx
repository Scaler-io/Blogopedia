import Link from 'next/link';
import type { PostCard as PostCardModel } from '@/features/posts/types';
import { formatPublishedDate } from '@/lib/format/date';
import chips from './chips.module.scss';
import styles from './featured-post-card.module.scss';
import { PostCoverFigure } from './post-cover-figure';

export interface FeaturedPostCardProps {
  post: PostCardModel;
  authorName: string;
}

export function FeaturedPostCard({ post, authorName }: FeaturedPostCardProps) {
  return (
    <article className={styles.card}>
      <div className={styles.copy}>
        <div className={styles.metaRow}>
          <Link href={`/categories/${post.category.slug}`} className={chips.category}>
            {post.category.name}
          </Link>
          <span className={chips.featured}>Featured</span>
          <time dateTime={post.publishedAt} className={chips.meta}>
            {formatPublishedDate(post.publishedAt)}
          </time>
        </div>

        <h3 className={styles.title}>
          <Link href={`/posts/${post.slug}`} className={styles.titleLink}>
            {post.title}
          </Link>
        </h3>
        <p className={styles.summary}>{post.summary}</p>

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
                  <Link href={`/tags/${tag.slug}`} className={chips.tag}>
                    #{tag.name}
                  </Link>
                </li>
              ))}
            </ul>
          ) : null}
        </footer>
      </div>

      <div className={styles.cover}>
        <PostCoverFigure
          tagNames={post.tags.map((tag) => tag.name)}
          categoryName={post.category.name}
          variant="card"
          caption={post.category.name}
        />
      </div>
    </article>
  );
}
