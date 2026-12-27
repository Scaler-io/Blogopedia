import type { Metadata } from 'next';
import { Suspense } from 'react';
import { EmptyState } from '@/components/ui/empty-state';
import { buildPageMetadata } from '@/lib/seo/metadata';

export async function generateMetadata(): Promise<Metadata> {
  return buildPageMetadata({
    title: 'Edit draft',
    description: 'Edit an existing article draft in the Blogopedia author studio.',
    canonicalPath: '/studio/posts',
    noIndex: true,
  });
}

async function DraftEditorPlaceholder({ params }: { params: Promise<{ postId: string }> }) {
  const { postId } = await params;

  return (
    <EmptyState
      icon="studio"
      kicker={`Draft · ${postId}`}
      title="Draft editing connects in feature F09"
      description="This route is reserved for editing an existing draft, viewing editorial rejection feedback, and resubmitting for review."
      actionLabel="Back to drafts"
      actionHref="/studio/posts"
    />
  );
}

export default function StudioEditPostPage({ params }: { params: Promise<{ postId: string }> }) {
  return (
    <div className="bp-stack">
      <header className="bp-stack">
        <h1>Edit draft</h1>
        <p className="bp-muted">
          Load and revise an existing author draft before submitting it to the review queue.
        </p>
      </header>

      <Suspense
        fallback={
          <div className="bp-card">
            <p className="bp-muted">Loading draft workspace…</p>
          </div>
        }
      >
        <DraftEditorPlaceholder params={params} />
      </Suspense>
    </div>
  );
}
