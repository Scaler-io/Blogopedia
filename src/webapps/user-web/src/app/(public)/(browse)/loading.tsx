export default function Loading() {
  return (
    <div className="bp-page" aria-busy="true" aria-live="polite">
      <div className="bp-card">
        <p className="bp-kicker">Loading</p>
        <p className="bp-muted">Preparing page content…</p>
      </div>
    </div>
  );
}
