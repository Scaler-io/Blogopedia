'use client';

export default function GlobalError({
  error,
  reset,
}: {
  error: Error & { digest?: string };
  reset: () => void;
}) {
  return (
    <html lang="en">
      <body>
        <main className="bp-page">
          <section className="bp-card bp-stack" role="alert">
            <p className="bp-kicker">Application error</p>
            <h1>Blogopedia encountered an unexpected error</h1>
            {error.digest ? (
              <p className="text-sm bp-muted">Support reference: {error.digest}</p>
            ) : null}
            <div className="bp-actions">
              <button type="button" className="bp-button" onClick={() => reset()}>
                Reload page
              </button>
            </div>
          </section>
        </main>
      </body>
    </html>
  );
}
