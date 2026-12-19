import type { AuthorSummary } from '@/features/authors/types';
import type { Category, PostCard, PostDetail, Tag } from '@/features/posts/types';

export const MOCK_CATEGORIES: readonly Category[] = [
  {
    categoryId: '11111111-1111-4111-8111-111111111101',
    name: 'Distributed Systems',
    slug: 'distributed-systems',
    description:
      'Service boundaries, messaging topologies, idempotency, and operational resilience in production.',
    isActive: true,
  },
  {
    categoryId: '11111111-1111-4111-8111-111111111102',
    name: 'Platform Security',
    slug: 'platform-security',
    description:
      'OIDC flows, server-side session architecture, token boundaries, and zero-trust API gateways.',
    isActive: true,
  },
  {
    categoryId: '11111111-1111-4111-8111-111111111103',
    name: 'Frontend Engineering',
    slug: 'frontend-engineering',
    description:
      'Server rendering, design systems, accessibility primitives, and predictable state management.',
    isActive: true,
  },
  {
    categoryId: '11111111-1111-4111-8111-111111111104',
    name: 'Data & Search',
    slug: 'data-and-search',
    description:
      'Polyglot persistence, read projections, full-text indexing, and cache invalidation patterns.',
    isActive: true,
  },
];

export const MOCK_TAGS: readonly Tag[] = [
  { tagId: '22222222-2222-4222-8222-222222222201', name: 'OIDC', slug: 'oidc' },
  { tagId: '22222222-2222-4222-8222-222222222202', name: 'YARP', slug: 'yarp' },
  { tagId: '22222222-2222-4222-8222-222222222203', name: 'Next.js', slug: 'nextjs' },
  { tagId: '22222222-2222-4222-8222-222222222204', name: 'PostgreSQL', slug: 'postgresql' },
  { tagId: '22222222-2222-4222-8222-222222222205', name: 'RabbitMQ', slug: 'rabbitmq' },
  { tagId: '22222222-2222-4222-8222-222222222206', name: 'Observability', slug: 'observability' },
  { tagId: '22222222-2222-4222-8222-222222222207', name: 'Elasticsearch', slug: 'elasticsearch' },
  { tagId: '22222222-2222-4222-8222-222222222208', name: 'Design Systems', slug: 'design-systems' },
];

export const MOCK_AUTHORS: readonly AuthorSummary[] = [
  {
    userId: 'author-claire-bennett',
    displayName: 'Claire Bennett',
    headline: 'Principal Platform Architect',
    bio: 'Writes about identity boundaries, reverse proxies, and keeping distributed systems calm under load.',
    avatarMediaId: null,
    websiteUrl: 'https://blogopedia.dev',
  },
  {
    userId: 'author-marcus-chen',
    displayName: 'Marcus Chen',
    headline: 'Staff Frontend Engineer',
    bio: 'Focuses on server-rendered web applications, accessible UI primitives, and durable design tokens.',
    avatarMediaId: null,
    websiteUrl: null,
  },
  {
    userId: 'author-priya-nair',
    displayName: 'Priya Nair',
    headline: 'Distributed Data Lead',
    bio: 'Explores event-driven projections, search relevance tuning, and pragmatic observability.',
    avatarMediaId: null,
    websiteUrl: null,
  },
];

function categoryAt(index: number): Category {
  const category = MOCK_CATEGORIES[index];
  if (!category) {
    throw new Error(`Missing mock category at index ${index}`);
  }
  return category;
}

function tagsAt(...indices: number[]): Tag[] {
  return indices.map((index) => {
    const tag = MOCK_TAGS[index];
    if (!tag) {
      throw new Error(`Missing mock tag at index ${index}`);
    }
    return tag;
  });
}

export const MOCK_POSTS: readonly PostDetail[] = [
  {
    postId: '33333333-3333-4333-8333-333333333301',
    slug: 'keeping-tokens-off-the-browser-with-a-nextjs-bff',
    title: 'Keeping tokens off the browser with a Next.js BFF',
    summary:
      'Why Blogopedia pairs server-rendered public pages with an opaque HttpOnly session cookie and a Gateway proxy instead of storing OIDC tokens in browser storage.',
    bodyMarkdown: [
      'Public publishing platforms pull in two directions at once. Readers and search engines expect complete HTML on the first response, while signed-in members expect personalized feeds, bookmarks, and authoring tools without exposing bearer tokens to client scripts.',
      'By treating the Next.js server as a confidential OIDC client, authorization codes are exchanged server-to-server and tokens stay inside Redis behind an opaque session cookie. Browser interactions call same-origin routes that attach the bearer header on the server before forwarding to the YARP Gateway.',
      'This boundary keeps domain services completely unaware of cookies while giving every page clean Open Graph metadata, canonical links, and predictable correlation tracing from edge to database.',
    ].join('\n\n'),
    authorId: 'author-claire-bennett',
    categoryId: categoryAt(1).categoryId,
    tagIds: tagsAt(0, 1, 2).map((t) => t.tagId),
    coverMediaId: null,
    attachmentMediaIds: [],
    status: 'Published',
    rejectReason: null,
    isFeatured: true,
    createdAt: '2026-12-10T09:00:00Z',
    updatedAt: '2026-12-12T14:30:00Z',
    submittedAt: '2026-12-11T10:00:00Z',
    publishedAt: '2026-12-12T15:00:00Z',
    unpublishedAt: null,
    category: categoryAt(1),
    tags: tagsAt(0, 1, 2),
  },
  {
    postId: '33333333-3333-4333-8333-333333333302',
    slug: 'designing-editorial-workflows-with-explicit-state-transitions',
    title: 'Designing editorial workflows with explicit state transitions',
    summary:
      'Separating creator drafts from editorial approval prevents accidental publication and gives every status change a clear audit trail.',
    bodyMarkdown: [
      'A calm publishing pipeline starts with explicit states: Draft, Submitted, InReview, Rejected, Published, and Unpublished. Each transition belongs to a specific permission rather than an implicit boolean flag.',
      'Authors iterate freely in their workspace and submit when ready. Content Managers claim items from the review queue, leave actionable feedback when requesting revisions, and publish approved work.',
      'Recording every transition as an immutable status-change entry powers both the editorial audit log and the author activity timeline without coupling services together.',
    ].join('\n\n'),
    authorId: 'author-priya-nair',
    categoryId: categoryAt(0).categoryId,
    tagIds: tagsAt(3, 4).map((t) => t.tagId),
    coverMediaId: null,
    attachmentMediaIds: [],
    status: 'Published',
    rejectReason: null,
    isFeatured: false,
    createdAt: '2026-12-08T08:00:00Z',
    updatedAt: '2026-12-09T11:20:00Z',
    submittedAt: '2026-12-08T16:00:00Z',
    publishedAt: '2026-12-09T12:00:00Z',
    unpublishedAt: null,
    category: categoryAt(0),
    tags: tagsAt(3, 4),
  },
  {
    postId: '33333333-3333-4333-8333-333333333303',
    slug: 'one-green-theme-across-nextjs-angular-and-razor-pages',
    title: 'One green theme across Next.js, Angular, and Razor pages',
    summary:
      'How shared CSS custom properties and small semantic classes keep three different UI runtimes visually cohesive without duplicating palettes.',
    bodyMarkdown: [
      'Multi-app platforms often drift visually when admin portals, public sites, and authentication screens each adopt their own component kit. Visitors feel the seam every time they cross from reading an article to signing in.',
      'Sharing a single token sheet of CSS custom properties lets Angular Material, Identity Server Razor pages, and Next.js CSS Modules reference the exact same ink, paper, surface, line, and forest-green accent values.',
      'Pairing those tokens with unstyled accessibility primitives keeps interactive drawers and menus keyboard-friendly while leaving every visual decision in one place.',
    ].join('\n\n'),
    authorId: 'author-marcus-chen',
    categoryId: categoryAt(2).categoryId,
    tagIds: tagsAt(2, 7).map((t) => t.tagId),
    coverMediaId: null,
    attachmentMediaIds: [],
    status: 'Published',
    rejectReason: null,
    isFeatured: false,
    createdAt: '2026-12-06T10:15:00Z',
    updatedAt: '2026-12-07T09:45:00Z',
    submittedAt: '2026-12-06T18:00:00Z',
    publishedAt: '2026-12-07T10:00:00Z',
    unpublishedAt: null,
    category: categoryAt(2),
    tags: tagsAt(2, 7),
  },
  {
    postId: '33333333-3333-4333-8333-333333333304',
    slug: 'correlation-ids-from-edge-request-to-background-worker',
    title: 'Correlation IDs from edge request to background worker',
    summary:
      'Propagating X-Correlation-Id through Next.js route handlers, YARP routes, domain APIs, and RabbitMQ consumers turns multi-service debugging into a single query.',
    bodyMarkdown: [
      'When a reader submits a comment or an author publishes a revision, work crosses multiple processes within milliseconds. Without a shared correlation identifier, structured logs stay stranded in separate silos.',
      'Generating or forwarding X-Correlation-Id at the outermost edge and carrying it on message headers links HTTP spans and asynchronous consumers inside Jaeger and Kibana.',
    ].join('\n\n'),
    authorId: 'author-claire-bennett',
    categoryId: categoryAt(0).categoryId,
    tagIds: tagsAt(1, 4, 5).map((t) => t.tagId),
    coverMediaId: null,
    attachmentMediaIds: [],
    status: 'Published',
    rejectReason: null,
    isFeatured: false,
    createdAt: '2026-12-04T07:30:00Z',
    updatedAt: '2026-12-05T13:00:00Z',
    submittedAt: '2026-12-04T15:00:00Z',
    publishedAt: '2026-12-05T13:30:00Z',
    unpublishedAt: null,
    category: categoryAt(0),
    tags: tagsAt(1, 4, 5),
  },
  {
    postId: '33333333-3333-4333-8333-333333333305',
    slug: 'indexing-published-posts-into-elasticsearch-with-workers',
    title: 'Indexing published posts into Elasticsearch with workers',
    summary:
      'Keeping full-text search eventually consistent through domain events so write latency on Content Service stays predictable.',
    bodyMarkdown: [
      'Coupling synchronous search index writes directly into editorial transactions makes publishing brittle whenever the search cluster restarts or rebalances shards.',
      'Publishing narrow domain events lets a dedicated Search Indexer Worker project published posts, author display names, and engagement counts into Elasticsearch at its own pace.',
    ].join('\n\n'),
    authorId: 'author-priya-nair',
    categoryId: categoryAt(3).categoryId,
    tagIds: tagsAt(4, 6).map((t) => t.tagId),
    coverMediaId: null,
    attachmentMediaIds: [],
    status: 'Published',
    rejectReason: null,
    isFeatured: false,
    createdAt: '2026-12-02T11:00:00Z',
    updatedAt: '2026-12-03T16:10:00Z',
    submittedAt: '2026-12-02T17:00:00Z',
    publishedAt: '2026-12-03T16:30:00Z',
    unpublishedAt: null,
    category: categoryAt(3),
    tags: tagsAt(4, 6),
  },
  {
    postId: '33333333-3333-4333-8333-333333333306',
    slug: 'per-request-redux-stores-in-react-server-component-apps',
    title: 'Per-request Redux stores in React Server Component apps',
    summary:
      'How to combine Server Components for indexable content with a per-request Redux Toolkit store for interactive client state.',
    bodyMarkdown: [
      'In a server-rendered React application, a module-scoped singleton store risks leaking state across concurrent requests on the Node server.',
      'Creating the Redux store inside a client StoreProvider seeded with serializable session state keeps Server Components lean while giving client leaves memoized selectors and RTK Query mutations.',
    ].join('\n\n'),
    authorId: 'author-marcus-chen',
    categoryId: categoryAt(2).categoryId,
    tagIds: tagsAt(2, 7).map((t) => t.tagId),
    coverMediaId: null,
    attachmentMediaIds: [],
    status: 'Published',
    rejectReason: null,
    isFeatured: false,
    createdAt: '2026-11-29T09:00:00Z',
    updatedAt: '2026-11-30T14:00:00Z',
    submittedAt: '2026-11-29T18:00:00Z',
    publishedAt: '2026-11-30T15:00:00Z',
    unpublishedAt: null,
    category: categoryAt(2),
    tags: tagsAt(2, 7),
  },
  {
    postId: '33333333-3333-4333-8333-333333333307',
    slug: 'two-tenant-identity-boundaries-for-readers-and-staff',
    title: 'Two-tenant identity boundaries for readers and staff',
    summary:
      'Isolating public reader accounts from editorial staff credentials with distinct stores, cookies, and permission claims.',
    bodyMarkdown: [
      'Treating staff administration and public community membership as separate tenants eliminates whole classes of privilege-escalation mistakes.',
      'Even when a person uses the same email address as both a reader and an administrator, distinct user stores, login routes, and tenant claims keep every token unambiguous at the Gateway.',
    ].join('\n\n'),
    authorId: 'author-claire-bennett',
    categoryId: categoryAt(1).categoryId,
    tagIds: tagsAt(0, 3).map((t) => t.tagId),
    coverMediaId: null,
    attachmentMediaIds: [],
    status: 'Published',
    rejectReason: null,
    isFeatured: false,
    createdAt: '2026-11-25T10:00:00Z',
    updatedAt: '2026-11-26T12:00:00Z',
    submittedAt: '2026-11-25T15:00:00Z',
    publishedAt: '2026-11-26T12:30:00Z',
    unpublishedAt: null,
    category: categoryAt(1),
    tags: tagsAt(0, 3),
  },
];

export function toPostCard(post: PostDetail): PostCard {
  return {
    postId: post.postId,
    slug: post.slug,
    title: post.title,
    summary: post.summary,
    authorId: post.authorId,
    category: post.category,
    tags: post.tags,
    coverMediaId: post.coverMediaId,
    publishedAt: post.publishedAt ?? post.createdAt,
    isFeatured: post.isFeatured,
  };
}
