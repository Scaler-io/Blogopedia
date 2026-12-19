export type PostStatus =
  | 'Draft'
  | 'Submitted'
  | 'InReview'
  | 'Rejected'
  | 'Published'
  | 'Unpublished';

export interface Category {
  categoryId: string;
  name: string;
  slug: string;
  description: string;
  isActive: boolean;
}

export interface Tag {
  tagId: string;
  name: string;
  slug: string;
}

export interface PostCard {
  postId: string;
  slug: string;
  title: string;
  summary: string;
  authorId: string;
  category: Category;
  tags: Tag[];
  coverMediaId: string | null;
  publishedAt: string;
  isFeatured: boolean;
}

export interface PostDetail {
  postId: string;
  slug: string;
  title: string;
  summary: string;
  bodyMarkdown: string;
  authorId: string;
  categoryId: string;
  tagIds: string[];
  coverMediaId: string | null;
  attachmentMediaIds: string[];
  status: PostStatus;
  rejectReason: string | null;
  isFeatured: boolean;
  createdAt: string;
  updatedAt: string;
  submittedAt: string | null;
  publishedAt: string | null;
  unpublishedAt: string | null;
  category: Category;
  tags: Tag[];
}

export interface PostsListQuery {
  category?: string;
  tag?: string;
  authorId?: string;
  featured?: boolean;
  q?: string;
  page?: number;
  pageSize?: number;
}
