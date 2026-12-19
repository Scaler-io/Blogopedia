import 'server-only';
import type { Metadata } from 'next';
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

export function buildAbsoluteUrl(pathname: string): string {
  const { SITE_URL } = getServerEnv();
  const base = SITE_URL.endsWith('/') ? SITE_URL.slice(0, -1) : SITE_URL;
  const path = pathname.startsWith('/') ? pathname : `/${pathname}`;
  return `${base}${path}`;
}

export function buildPageMetadata(input: PageMetadataInput): Metadata {
  const canonicalUrl = buildAbsoluteUrl(input.canonicalPath);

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
