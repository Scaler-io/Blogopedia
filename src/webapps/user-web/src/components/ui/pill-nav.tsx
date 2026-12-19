import type { Route } from 'next';
import Link from 'next/link';
import styles from './pill-nav.module.scss';

export interface PillNavItem {
  href: Route;
  label: string;
  active?: boolean;
}

export interface PillNavProps {
  label: string;
  items: readonly PillNavItem[];
}

export function PillNav({ label, items }: PillNavProps) {
  return (
    <nav className={styles.nav} aria-label={label}>
      {items.map((item) => (
        <Link
          key={item.href}
          href={item.href}
          className={item.active ? `${styles.pill} ${styles.active}` : styles.pill}
          aria-current={item.active ? 'page' : undefined}
        >
          {item.label}
        </Link>
      ))}
    </nav>
  );
}
