import type { MetadataRoute } from 'next';
import { connection } from 'next/server';
import { buildAbsoluteUrl } from '@/lib/seo/metadata';

export default async function robots(): Promise<MetadataRoute.Robots> {
  await connection();

  return {
    rules: [
      {
        userAgent: '*',
        allow: '/',
        disallow: ['/me', '/studio', '/notifications', '/auth', '/api'],
      },
    ],
    sitemap: buildAbsoluteUrl('/sitemap.xml'),
  };
}
