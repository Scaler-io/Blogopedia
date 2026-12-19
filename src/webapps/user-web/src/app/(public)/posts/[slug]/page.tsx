import type { Metadata } from 'next';
import Link from 'next/link';
import { notFound } from 'next/navigation';
import { BpIcon } from '@/components/icons/bp-icon';
import chips from '@/components/ui/chips.module.scss';
import { PostCoverFigure } from '@/components/ui/post-cover-figure';
import { getAuthorById } from '@/features/authors/server/loaders';
import { getAllPublishedPostSlugs, getPublishedPostBySlug } from '@/features/posts/server/loaders';
import { formatPublishedDate } from '@/lib/format/date';
import { formatReadingTime } from '@/lib/format/reading-time';
import { buildPageMetadata } from '@/lib/seo/metadata';
import styles from './post-detail.module.scss';

export async function generateStaticParams(): Promise<{ slug: string }[]> {
  const slugs = await getAllPublishedPostSlugs();
  return slugs.map((slug) => ({ slug }));
}

export async function generateMetadata({
  params,
}: {
  params: Promise<{ slug: string }>;
}): Promise<Metadata> {
  const { slug } = await params;
  const post = await getPublishedPostBySlug(slug);

  if (!post) {
    return buildPageMetadata({
      title: 'Article not found',
      description: 'The requested article could not be found.',
      canonicalPath: `/posts/${slug}`,
      noIndex: true,
    });
  }

  const author = await getAuthorById(post.authorId);

  return buildPageMetadata({
    title: post.title,
    description: post.summary,
    canonicalPath: `/posts/${post.slug}`,
    openGraphType: 'article',
    publishedTime: post.publishedAt ?? undefined,
    authorName: author?.displayName ?? post.authorId,
  });
}

export default async function PostDetailPage({ params }: { params: Promise<{ slug: string }> }) {
  const { slug } = await params;
  const post = await getPublishedPostBySlug(slug);

  if (!post) {
    notFound();
  }

  const author = await getAuthorById(post.authorId);
  const authorName = author?.displayName ?? post.authorId;
  const publishedDate = post.publishedAt ?? post.createdAt;
  const readingTime = formatReadingTime(post.bodyMarkdown);
  const paragraphs = post.bodyMarkdown
    .split(/\n\s*\n/)
    .map((paragraph) => paragraph.trim())
    .filter((paragraph) => paragraph.length > 0);
  const tagNames = post.tags.map((tag) => tag.name);

  return (
    <div className={styles.page}>
      <article className={styles.sheet}>
        <div className={styles.topRow}>
          <div className={styles.topMeta}>
            <Link
              href={`/categories/${post.category.slug}`}
              className={`${chips.category} ${styles.desktopOnly}`}
            >
              {post.category.name}
            </Link>
            <time dateTime={publishedDate} className={chips.meta}>
              {formatPublishedDate(publishedDate)}
            </time>
          </div>
          <Link href="/" className={`${styles.backLink} ${styles.desktopOnly}`}>
            <BpIcon name="chevron-left" size={16} />
            All articles
          </Link>
          <span className={`${chips.meta} ${styles.mobileOnly}`}>{readingTime}</span>
        </div>

        <header className={styles.header}>
          <h1 className={styles.title}>{post.title}</h1>
          <p className={styles.summary}>{post.summary}</p>
          <div className={styles.byline}>
            <p className={styles.authorLine}>
              <span className={styles.desktopInline}>Written by </span>
              <Link href={`/authors/${post.authorId}`} className={styles.authorLink}>
                {authorName}
              </Link>
              {author?.headline ? (
                <>
                  <span className={styles.desktopInline}> · </span>
                  <span className={styles.authorHeadline}>{author.headline}</span>
                </>
              ) : null}
            </p>
            <span className={`${chips.meta} ${styles.desktopOnly}`}>{readingTime}</span>
          </div>
        </header>

        <PostCoverFigure
          tagNames={tagNames}
          categoryName={post.category.name}
          variant="article"
          caption={`Figure 1 — ${post.category.name}: ${tagNames.join(', ')}.`}
        />

        <div className={styles.body}>
          {paragraphs.map((paragraph, index) => (
            <p key={`${post.postId}-p-${index}`}>{paragraph}</p>
          ))}
        </div>

        {post.tags.length > 0 ? (
          <div className={styles.tags} aria-label="Article tags">
            <BpIcon name="tag" size={16} className={styles.tagIcon} />
            {post.tags.map((tag) => (
              <Link key={tag.tagId} href={`/tags/${tag.slug}`} className={chips.tagSoft}>
                #{tag.name}
              </Link>
            ))}
          </div>
        ) : null}

        <section className={styles.comments} aria-labelledby="comments-heading">
          <div className={styles.commentsHead}>
            <h2 id="comments-heading" className={styles.commentsTitle}>
              Comments
            </h2>
            <span className={`${chips.meta} ${styles.desktopOnly}`}>0 replies</span>
          </div>
          <div className={styles.commentsEmpty}>
            <span className={styles.commentsIcon}>
              <BpIcon name="comment" size={20} />
            </span>
            <div className={styles.commentsCopy}>
              <h3 className={styles.commentsEmptyTitle}>No comments yet</h3>
              <p className={styles.commentsEmptyText}>
                Sign in to start a thoughtful discussion on this article.
              </p>
            </div>
          </div>
        </section>
      </article>
    </div>
  );
}
