import type { Route } from 'next';
import Link from 'next/link';
import { BpIcon, type BpIconName } from '@/components/icons/bp-icon';
import styles from './empty-state.module.scss';

export interface EmptyStateProps {
  icon?: BpIconName;
  kicker?: string;
  title: string;
  description: string;
  actionLabel?: string;
  actionHref?: Route | (string & {});
}

export function EmptyState({
  icon = 'studio',
  kicker,
  title,
  description,
  actionLabel,
  actionHref,
}: EmptyStateProps) {
  return (
    <section className={`bp-card ${styles.panel}`}>
      <span className={styles.iconWrap}>
        <BpIcon name={icon} size={22} />
      </span>
      {kicker ? <p className="bp-kicker">{kicker}</p> : null}
      <h2>{title}</h2>
      <p className={styles.description}>{description}</p>
      {actionLabel && actionHref ? (
        <div className="bp-actions mt-2">
          {typeof actionHref === 'string' && /^https?:\/\//.test(actionHref) ? (
            <a href={actionHref} className="bp-button-secondary">
              {actionLabel}
            </a>
          ) : (
            <Link href={actionHref as Route} className="bp-button-secondary">
              {actionLabel}
            </Link>
          )}
        </div>
      ) : null}
    </section>
  );
}
