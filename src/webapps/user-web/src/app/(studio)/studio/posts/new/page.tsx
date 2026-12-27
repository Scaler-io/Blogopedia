import type { Metadata } from 'next';
import { EmptyState } from '@/components/ui/empty-state';
import { buildPageMetadata } from '@/lib/seo/metadata';

export async function generateMetadata(): Promise<Metadata> {
  return buildPageMetadata({
    title: 'New draft',
    description: 'Start a new article draft in the Blogopedia author studio.',
    canonicalPath: '/studio/posts/new',
    noIndex: true,
  });
}

export default function StudioNewPostPage() {
  return (
    <div className="bp-stack">
      <header className="bp-stack">
        <h1>New draft</h1>
        <p className="bp-muted">
          The Markdown editor, category and tag pickers, and media uploader connect to Content
          Service in feature F09.
        </p>
      </header>

      <EmptyState
        icon="studio"
        kicker="Editor placeholder"
        title="Creator editor arrives in feature F09"
        description="Authors will compose Markdown drafts, attach cover media, and submit posts for Content Manager review here."
        actionLabel="Back to drafts"
        actionHref="/studio/posts"
      />
    </div>
  );
}
