import 'server-only';
import type { Metadata } from 'next';
import { connection } from 'next/server';
import { getServerEnv } from '@/lib/config/env';

export const SITE_NAME = 'Blogopedia';
export const DEFAULT_DESCRIPTION =
  'Thoughtful technical writing, essays, and field notes curated by the Blogopedia editorial community.';

export interface PageMetadataInput {
  title: string;
  description: string;
  canonicalPath: string;
  noIndex?: boolean;
  openGraphType?: 'website' | 'article' | 'profile';
  publishedTime?: string;
  authorName?: string;
}

function normalizeSiteUrl(siteUrl: string): string {
  return siteUrl.endsWith('/') ? siteUrl.slice(0, -1) : siteUrl;
}

export async function getSiteUrl(): Promise<string> {
  // SITE_URL is a runtime env var. Reading it during prerender would bake the
  // image-build default into canonical, Open Graph, sitemap, and robots URLs.
  await connection();
  return normalizeSiteUrl(getServerEnv().SITE_URL);
}

export async function buildAbsoluteUrl(pathname: string): Promise<string> {
  const base = await getSiteUrl();
  const path = pathname.startsWith('/') ? pathname : `/${pathname}`;
  return `${base}${path}`;
}

export async function buildPageMetadata(input: PageMetadataInput): Promise<Metadata> {
  const canonicalUrl = await buildAbsoluteUrl(input.canonicalPath);

  return {
    title: input.title,
    description: input.description,
    alternates: {
      canonical: canonicalUrl,
    },
    robots: input.noIndex ? { index: false, follow: true } : { index: true, follow: true },
    openGraph: {
      title: `${input.title} · ${SITE_NAME}`,
      description: input.description,
      url: canonicalUrl,
      siteName: SITE_NAME,
      type: input.openGraphType ?? 'website',
      ...(input.openGraphType === 'article'
        ? {
            publishedTime: input.publishedTime,
            authors: input.authorName ? [input.authorName] : undefined,
          }
        : {}),
    },
    twitter: {
      card: 'summary_large_image',
      title: `${input.title} · ${SITE_NAME}`,
      description: input.description,
    },
  };
}
