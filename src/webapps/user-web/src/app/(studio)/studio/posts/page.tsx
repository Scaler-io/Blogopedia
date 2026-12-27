import type { Metadata } from 'next';
import { EmptyState } from '@/components/ui/empty-state';
import { buildPageMetadata } from '@/lib/seo/metadata';

export async function generateMetadata(): Promise<Metadata> {
  return buildPageMetadata({
    title: 'My drafts',
    description: 'Manage drafts and submitted articles in the Blogopedia author workspace.',
    canonicalPath: '/studio/posts',
    noIndex: true,
  });
}

export default function StudioPostsPage() {
  return (
    <div className="bp-stack">
      <header className="bp-stack">
        <h1>My drafts</h1>
        <p className="bp-muted">
          Create drafts, upload media covers, and submit articles for editorial review in feature
          F09.
        </p>
      </header>

      <EmptyState
        icon="studio"
        kicker="No drafts"
        title="You have not started any drafts yet"
        description="Open the draft editor placeholder to preview where authors write and submit articles."
        actionLabel="New draft"
        actionHref="/studio/posts/new"
      />
    </div>
  );
}
