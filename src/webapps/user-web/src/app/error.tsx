'use client';

import Link from 'next/link';

export default function ErrorBoundary({
  error,
  reset,
}: {
  error: Error & { digest?: string };
  reset: () => void;
}) {
  return (
    <main className="bp-shell-main bp-page">
      <section className="bp-card bp-stack" role="alert">
        <p className="bp-kicker">Unexpected error</p>
        <h1>Something went wrong while loading this page</h1>
        <p className="bp-muted">
          Please try again. If the problem continues, use the reference below when reporting the
          issue.
        </p>
        {error.digest ? (
          <p className="text-sm bp-muted">Support reference: {error.digest}</p>
        ) : null}
        <div className="bp-actions">
          <button type="button" className="bp-button" onClick={() => reset()}>
            Try again
          </button>
          <Link href="/" className="bp-button-secondary">
            Return home
          </Link>
        </div>
      </section>
    </main>
  );
}
