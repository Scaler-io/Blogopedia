import type { AuthorSummary } from '@/features/authors/types';
import type { PostCard as PostCardModel } from '@/features/posts/types';
import { PostCard, type PostCardProps } from './post-card';
import styles from './post-grid.module.scss';

export interface PostGridProps {
  posts: readonly PostCardModel[];
  authorsMap: ReadonlyMap<string, AuthorSummary>;
  headingLevel?: PostCardProps['headingLevel'];
}

export function PostGrid({ posts, authorsMap, headingLevel }: PostGridProps) {
  return (
    <div className={styles.grid}>
      {posts.map((post) => (
        <PostCard
          key={post.postId}
          post={post}
          authorName={authorsMap.get(post.authorId)?.displayName ?? post.authorId}
          headingLevel={headingLevel}
        />
      ))}
    </div>
  );
}
