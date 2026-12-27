import { Suspense } from 'react';
import { connection } from 'next/server';

async function Connection() {
  await connection();
  return null;
}

// Cache Components requires a dynamic marker when generateMetadata reads
// request-time SITE_URL and the rest of the route can still be prerendered.
export function RuntimeMetadataMarker() {
  return (
    <Suspense fallback={null}>
      <Connection />
    </Suspense>
  );
}
