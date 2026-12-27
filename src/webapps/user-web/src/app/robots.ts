import type { MetadataRoute } from 'next';
import { buildAbsoluteUrl } from '@/lib/seo/metadata';

export default async function robots(): Promise<MetadataRoute.Robots> {
  return {
    rules: [
      {
        userAgent: '*',
        allow: '/',
        disallow: ['/me', '/studio', '/notifications', '/auth', '/api'],
      },
    ],
    sitemap: await buildAbsoluteUrl('/sitemap.xml'),
  };
}
