import type { ReactNode } from 'react';
import styles from './page-intro.module.scss';

export interface PageIntroProps {
  kicker: string;
  title: string;
  lead?: string;
  children?: ReactNode;
}

export function PageIntro({ kicker, title, lead, children }: PageIntroProps) {
  return (
    <section className={styles.intro}>
      <div className={styles.copy}>
        <p className={styles.kicker}>{kicker}</p>
        <h1 className={styles.title}>{title}</h1>
        {lead ? <p className={styles.lead}>{lead}</p> : null}
      </div>
      {children}
    </section>
  );
}
