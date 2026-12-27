import type { Route } from 'next';
import Link from 'next/link';
import { Suspense } from 'react';
import { BpIcon } from '@/components/icons/bp-icon';
import { getActiveCategories } from '@/features/posts/server/loaders';
import { getServerEnv } from '@/lib/config/env';
import { HeaderAccountActions, HeaderAccountActionsFallback } from './header-account-actions';
import { PrimaryNav, PrimaryNavLinks, type PrimaryNavItem } from './primary-nav';
import styles from './site-header.module.scss';

export interface SiteHeaderMobileContext {
  backHref: Route;
  backLabel: string;
  badge?: string;
}

export interface SiteHeaderProps {
  activeHref?: Route;
  mobileContext?: SiteHeaderMobileContext;
}

export async function SiteHeader({ activeHref, mobileContext }: SiteHeaderProps = {}) {
  const [categories, env] = await Promise.all([
    getActiveCategories(),
    Promise.resolve(getServerEnv()),
  ]);
  const identityBase = env.IDENTITY_SERVER_PUBLIC_URL.replace(/\/$/, '');
  const registerUrl = `${identityBase}/user/account/register`;
  const accountCenterUrl = `${identityBase}/user/account/manage`;

  const navItems: PrimaryNavItem[] = [
    { href: '/', label: 'Home' },
    ...categories.map((category) => ({
      href: `/categories/${category.slug}` as Route,
      label: category.name,
    })),
    { href: '/search', label: 'Search' },
    { href: '/studio', label: 'Studio' },
  ];

  const headerClassName = mobileContext
    ? `bp-nav ${styles.header} ${styles.withContext}`
    : `bp-nav ${styles.header}`;

  return (
    <header className={headerClassName}>
      <div className={`bp-container ${styles.headerInner}`}>
        {mobileContext ? (
          <div className={styles.contextBar}>
            <Link href={mobileContext.backHref} className={styles.backLink}>
              <BpIcon name="chevron-left" size={16} />
              <span>{mobileContext.backLabel}</span>
            </Link>
            {mobileContext.badge ? (
              <span className={styles.contextBadge}>{mobileContext.badge}</span>
            ) : null}
          </div>
        ) : null}

        <div className={styles.leftCluster}>
          <Link href="/" className={`bp-brand ${styles.brand}`}>
            <BpIcon name="brand" className="bp-brand-leaf" size={24} />
            <span>Blogopedia</span>
          </Link>

          <Suspense
            fallback={<PrimaryNavLinks items={navItems} activeHref={activeHref} pathname={null} />}
          >
            <PrimaryNav items={navItems} activeHref={activeHref} />
          </Suspense>
        </div>

        <div className={styles.actions}>
          <Suspense
            fallback={
              <HeaderAccountActionsFallback
                categories={categories}
                registerUrl={registerUrl}
                accountCenterUrl={accountCenterUrl}
              />
            }
          >
            <HeaderAccountActions
              categories={categories}
              registerUrl={registerUrl}
              accountCenterUrl={accountCenterUrl}
            />
          </Suspense>
        </div>
      </div>
    </header>
  );
}
