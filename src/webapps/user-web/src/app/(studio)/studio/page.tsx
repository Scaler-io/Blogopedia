import type { Metadata } from 'next';
import { EmptyState } from '@/components/ui/empty-state';
import { buildPageMetadata } from '@/lib/seo/metadata';

export async function generateMetadata(): Promise<Metadata> {
  return buildPageMetadata({
    title: 'Author dashboard',
    description: 'Personalised activity, editorial review timeline, and article metrics.',
    canonicalPath: '/studio',
    noIndex: true,
  });
}

export default function StudioDashboardPage() {
  return (
    <div className="bp-stack">
      <header className="bp-stack">
        <h1>Author dashboard</h1>
        <p className="bp-muted">
          Track draft reviews, reader engagement, and recent comments on your articles. Author
          permissions attach in feature F03 and live activity metrics arrive in feature F14.
        </p>
      </header>

      <EmptyState
        icon="studio"
        kicker="Workspace preview"
        title="No author activity yet"
        description="Once creator drafts (F09) and the author dashboard (F14) are connected, your submission status and reader metrics will appear here."
        actionLabel="View drafts workspace"
        actionHref="/studio/posts"
      />
    </div>
  );
}
