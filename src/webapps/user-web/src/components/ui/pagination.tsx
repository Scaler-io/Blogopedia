import type { Route } from 'next';
import Link from 'next/link';
import { BpIcon } from '@/components/icons/bp-icon';
import styles from './pagination.module.scss';

export interface PaginationProps {
  basePath: string;
  page: number;
  pageSize: number;
  totalCount: number;
  extraQuery?: Record<string, string | undefined>;
}

function buildPageHref(
  basePath: string,
  targetPage: number,
  extraQuery?: Record<string, string | undefined>,
): Route {
  const params = new URLSearchParams();
  if (extraQuery) {
    for (const [key, value] of Object.entries(extraQuery)) {
      if (value) {
        params.set(key, value);
      }
    }
  }
  if (targetPage > 1) {
    params.set('page', String(targetPage));
  }
  const queryString = params.toString();
  return (queryString ? `${basePath}?${queryString}` : basePath) as Route;
}

export function Pagination({ basePath, page, pageSize, totalCount, extraQuery }: PaginationProps) {
  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));
  if (totalPages <= 1) {
    return null;
  }

  const hasPrevious = page > 1;
  const hasNext = page < totalPages;
  const previousClassName = styles.button;
  const nextClassName = `${styles.button} ${styles.primary}`;

  return (
    <nav className={styles.nav} aria-label="Pagination">
      <p className={styles.status}>
        Page {page} of {totalPages} ({totalCount} posts)
      </p>
      <div className={styles.actions}>
        {hasPrevious ? (
          <Link href={buildPageHref(basePath, page - 1, extraQuery)} className={nextClassName}>
            <BpIcon name="chevron-left" size={16} />
            Previous
          </Link>
        ) : (
          <button type="button" className={previousClassName} disabled>
            <BpIcon name="chevron-left" size={16} />
            Previous
          </button>
        )}

        {hasNext ? (
          <Link href={buildPageHref(basePath, page + 1, extraQuery)} className={nextClassName}>
            Next
            <BpIcon name="chevron-right" size={16} />
          </Link>
        ) : (
          <button type="button" className={previousClassName} disabled>
            Next
            <BpIcon name="chevron-right" size={16} />
          </button>
        )}
      </div>
    </nav>
  );
}
