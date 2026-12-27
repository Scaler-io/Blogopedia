'use client';

import type { Route } from 'next';
import Link from 'next/link';
import { usePathname } from 'next/navigation';
import styles from './site-header.module.scss';

export interface PrimaryNavItem {
  href: Route;
  label: string;
}

export interface PrimaryNavProps {
  items: readonly PrimaryNavItem[];
  activeHref?: Route;
}

function isActive(href: string, pathname: string | null, activeHref?: string): boolean {
  if (activeHref) {
    return href === activeHref;
  }
  if (!pathname) {
    return false;
  }
  if (href === '/') {
    return pathname === '/';
  }
  return pathname === href || pathname.startsWith(`${href}/`);
}

export function PrimaryNavLinks({
  items,
  activeHref,
  pathname,
}: PrimaryNavProps & { pathname: string | null }) {
  return (
    <nav className={styles.desktopNav} aria-label="Primary">
      {items.map((item) => {
        const active = isActive(item.href, pathname, activeHref);
        return (
          <Link
            key={item.href}
            href={item.href}
            prefetch={item.href === '/studio' ? false : undefined}
            className={active ? `${styles.navLink} ${styles.navLinkActive}` : styles.navLink}
            aria-current={active ? 'page' : undefined}
          >
            {item.label}
          </Link>
        );
      })}
    </nav>
  );
}

export function PrimaryNav(props: PrimaryNavProps) {
  const pathname = usePathname();
  return <PrimaryNavLinks {...props} pathname={pathname} />;
}
