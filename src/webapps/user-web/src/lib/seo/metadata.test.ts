import { afterEach, describe, expect, it, vi } from 'vitest';
import { buildAbsoluteUrl, buildPageMetadata } from '@/lib/seo/metadata';

vi.mock('next/server', () => ({
  connection: vi.fn(async () => undefined),
}));

describe('SEO URLs', () => {
  afterEach(() => {
    vi.unstubAllEnvs();
  });

  it('builds canonical and Open Graph URLs from the runtime SITE_URL', async () => {
    vi.stubEnv('SITE_URL', 'http://localhost:4301/');

    await expect(buildAbsoluteUrl('/posts/example')).resolves.toBe(
      'http://localhost:4301/posts/example',
    );

    const metadata = await buildPageMetadata({
      title: 'Example',
      description: 'Example description',
      canonicalPath: '/posts/example',
    });

    expect(metadata.alternates?.canonical).toBe('http://localhost:4301/posts/example');
    expect(metadata.openGraph?.url).toBe('http://localhost:4301/posts/example');
  });
});
