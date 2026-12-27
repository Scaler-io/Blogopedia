'use client';

import * as Dialog from '@radix-ui/react-dialog';
import Link from 'next/link';
import { BpIcon } from '@/components/icons/bp-icon';
import type { Category } from '@/features/posts/types';
import { useAppDispatch, useAppSelector } from '@/store/hooks';
import type { SessionUserSummary } from '@/store/slices/session-slice';
import { selectMobileNavOpen, setMobileNavOpen } from '@/store/slices/ui-slice';
import styles from './site-header.module.scss';

export interface MobileNavDrawerProps {
  categories: readonly Category[];
  registerUrl: string;
  accountCenterUrl: string;
  isAuthenticated: boolean;
  user: SessionUserSummary | null;
}

export function MobileNavDrawer({
  categories,
  registerUrl,
  accountCenterUrl,
  isAuthenticated,
  user,
}: MobileNavDrawerProps) {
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
                <Link href="/studio" prefetch={false} className={styles.drawerLink} onClick={closeDrawer}>
                  <span>Author studio</span>
                  <BpIcon name="studio" size={16} />
                </Link>
              </li>
              <li>
                <Link href="/me/bookmarks" prefetch={false} className={styles.drawerLink} onClick={closeDrawer}>
                  <span>Bookmarks</span>
                  <BpIcon name="bookmark" size={16} />
                </Link>
              </li>
              <li>
                <Link
                  href="/notifications"
                  prefetch={false}
                  className={styles.drawerLink}
                  onClick={closeDrawer}
                >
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
            {isAuthenticated && user ? (
              <>
                <p className={styles.drawerDescription}>Signed in as {user.name}</p>
                <a href={accountCenterUrl} className="bp-button-secondary bp-button-block">
                  Account center
                </a>
                <form action="/auth/logout" method="post">
                  <button type="submit" className="bp-button bp-button-block">
                    Sign out
                  </button>
                </form>
              </>
            ) : (
              <>
                <a href={registerUrl} className="bp-button bp-button-block">
                  Register
                </a>
                <a href="/auth/login" className="bp-button-secondary bp-button-block">
                  Sign in
                </a>
              </>
            )}
          </div>
        </Dialog.Content>
      </Dialog.Portal>
    </Dialog.Root>
  );
}
