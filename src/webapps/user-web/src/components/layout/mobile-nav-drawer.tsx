'use client';

import * as Dialog from '@radix-ui/react-dialog';
import Link from 'next/link';
import { BpIcon } from '@/components/icons/bp-icon';
import type { Category } from '@/features/posts/types';
import { useAppDispatch, useAppSelector } from '@/store/hooks';
import { selectMobileNavOpen, setMobileNavOpen } from '@/store/slices/ui-slice';
import styles from './site-header.module.scss';

export interface MobileNavDrawerProps {
  categories: readonly Category[];
  registerUrl: string;
}

export function MobileNavDrawer({ categories, registerUrl }: MobileNavDrawerProps) {
  const open = useAppSelector(selectMobileNavOpen);
  const dispatch = useAppDispatch();

  const closeDrawer = () => dispatch(setMobileNavOpen(false));

  return (
    <Dialog.Root open={open} onOpenChange={(nextOpen) => dispatch(setMobileNavOpen(nextOpen))}>
      <Dialog.Trigger asChild>
        <button type="button" className={styles.mobileTrigger} aria-label="Open navigation menu">
          <BpIcon name="menu" size={18} />
        </button>
      </Dialog.Trigger>

      <Dialog.Portal>
        <Dialog.Overlay className={styles.overlay} />
        <Dialog.Content className={styles.drawer}>
          <div>
            <div className={styles.drawerHeader}>
              <div>
                <Dialog.Title className={styles.drawerTitle}>Blogopedia</Dialog.Title>
                <Dialog.Description className={styles.drawerDescription}>
                  Browse topics, search articles, or open the workspace.
                </Dialog.Description>
              </div>
              <Dialog.Close asChild>
                <button type="button" className="bp-button-secondary" aria-label="Close menu">
                  <BpIcon name="close" size={16} />
                </button>
              </Dialog.Close>
            </div>

            <p className={styles.drawerSectionLabel}>Explore</p>
            <ul className={styles.drawerLinks}>
              <li>
                <Link href="/" className={styles.drawerLink} onClick={closeDrawer}>
                  <span>Home</span>
                  <BpIcon name="arrow-right" size={16} />
                </Link>
              </li>
              <li>
                <Link href="/search" className={styles.drawerLink} onClick={closeDrawer}>
                  <span>Search</span>
                  <BpIcon name="search" size={16} />
                </Link>
              </li>
              <li>
                <Link href="/studio" className={styles.drawerLink} onClick={closeDrawer}>
                  <span>Author studio</span>
                  <BpIcon name="studio" size={16} />
                </Link>
              </li>
              <li>
                <Link href="/me/bookmarks" className={styles.drawerLink} onClick={closeDrawer}>
                  <span>Bookmarks</span>
                  <BpIcon name="bookmark" size={16} />
                </Link>
              </li>
              <li>
                <Link href="/notifications" className={styles.drawerLink} onClick={closeDrawer}>
                  <span>Notifications</span>
                  <BpIcon name="notifications" size={16} />
                </Link>
              </li>
            </ul>

            <p className={styles.drawerSectionLabel}>Categories</p>
            <ul className={styles.drawerLinks}>
              {categories.map((category) => (
                <li key={category.categoryId}>
                  <Link
                    href={`/categories/${category.slug}`}
                    className={styles.drawerLink}
                    onClick={closeDrawer}
                  >
                    <span>{category.name}</span>
                    <BpIcon name="chevron-right" size={16} />
                  </Link>
                </li>
              ))}
            </ul>
          </div>

          <div className={styles.drawerActions}>
            <a href={registerUrl} className="bp-button bp-button-block">
              Register
            </a>
            <button
              type="button"
              className="bp-button-secondary bp-button-block"
              disabled
              title="Sign-in connects in feature F03"
            >
              Sign in (coming in F03)
            </button>
          </div>
        </Dialog.Content>
      </Dialog.Portal>
    </Dialog.Root>
  );
}
