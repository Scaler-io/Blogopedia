import type { Metadata } from 'next';
import { Titillium_Web } from 'next/font/google';
import type { ReactNode } from 'react';
import { RuntimeMetadataMarker } from '@/components/layout/runtime-metadata-marker';
import { SiteFooter } from '@/components/layout/site-footer';
import { DEFAULT_DESCRIPTION, getSiteUrl, SITE_NAME } from '@/lib/seo/metadata';
import { initialSessionState } from '@/store/slices/session-slice';
import { StoreProvider } from '@/store/store-provider';
import '@/styles/globals.scss';

const titilliumWeb = Titillium_Web({
  subsets: ['latin'],
  weight: ['400', '600', '700'],
  variable: '--font-titillium-web',
  display: 'swap',
});

export async function generateMetadata(): Promise<Metadata> {
  const siteUrl = await getSiteUrl();
  return {
    metadataBase: new URL(siteUrl),
    title: {
      default: SITE_NAME,
      template: `%s · ${SITE_NAME}`,
    },
    description: DEFAULT_DESCRIPTION,
    icons: {
      icon: '/icon.svg',
    },
  };
}

export default function RootLayout({ children }: { children: ReactNode }) {
  return (
    <html lang="en" className={titilliumWeb.variable}>
      <body>
        <StoreProvider preloadedState={{ session: initialSessionState }}>
          <div className="bp-shell">
            <RuntimeMetadataMarker />
            {children}
            <SiteFooter />
          </div>
        </StoreProvider>
      </body>
    </html>
  );
}
