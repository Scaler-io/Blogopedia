import type { Metadata } from 'next';
import { EmptyState } from '@/components/ui/empty-state';
import { buildPageMetadata } from '@/lib/seo/metadata';

export async function generateMetadata(): Promise<Metadata> {
  return buildPageMetadata({
    title: 'Notifications',
    description: 'Editorial updates, replies, and account alerts.',
    canonicalPath: '/notifications',
    noIndex: true,
  });
}

export default function NotificationsPage() {
  return (
    <div className="bp-page">
      <header className="bp-stack mb-5">
        <p className="bp-kicker">Inbox</p>
        <h1>Notifications</h1>
        <p className="bp-muted">
          Editorial review updates and comment replies appear here once in-app notifications land in
          feature F17.
        </p>
      </header>

      <EmptyState
        icon="notifications"
        kicker="All caught up"
        title="No notifications yet"
        description="When your drafts are reviewed or readers reply to your articles, updates will appear here."
        actionLabel="Return to home feed"
        actionHref="/"
      />
    </div>
  );
}
