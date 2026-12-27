import Link from 'next/link';
import { BpIcon } from '@/components/icons/bp-icon';
import { getActiveCategories } from '@/features/posts/server/loaders';
import styles from './site-footer.module.scss';

export async function SiteFooter() {
  const categories = await getActiveCategories();

  return (
    <footer className={styles.footer}>
      <div className={`bp-container ${styles.grid}`}>
        <div className={styles.brandColumn}>
          <Link href="/" className={styles.brandRow}>
            <BpIcon name="brand" className={styles.brandIcon} size={20} />
            <span>Blogopedia</span>
          </Link>
          <p className={styles.tagline}>
            Editorial essays, engineering deep dives, and architecture notes published by the
            Blogopedia community.
          </p>
        </div>

        <div className={styles.linkColumn}>
          <h2 className={styles.heading}>Categories</h2>
          <ul className={styles.linkList}>
            {categories.map((category) => (
              <li key={category.categoryId}>
                <Link href={`/categories/${category.slug}`}>{category.name}</Link>
              </li>
            ))}
          </ul>
        </div>

        <div className={styles.linkColumn}>
          <h2 className={styles.heading}>Reader &amp; Studio</h2>
          <ul className={styles.linkList}>
            <li>
              <Link href="/search">Search articles</Link>
            </li>
            <li>
              <Link href="/me/bookmarks" prefetch={false}>
                Saved bookmarks
              </Link>
            </li>
            <li>
              <Link href="/notifications" prefetch={false}>
                Notifications
              </Link>
            </li>
            <li>
              <Link href="/studio" prefetch={false}>
                Author studio
              </Link>
            </li>
          </ul>
        </div>
      </div>
    </footer>
  );
}
