'use client';

import * as Dialog from '@radix-ui/react-dialog';
import { useState } from 'react';
import { BpIcon } from '@/components/icons/bp-icon';
import type { SessionUserSummary } from '@/store/slices/session-slice';
import styles from './site-header.module.scss';

export interface AccountMenuProps {
  registerUrl: string;
  accountCenterUrl: string;
  isAuthenticated: boolean;
  user: SessionUserSummary | null;
}

export function AccountMenu({
  registerUrl,
  accountCenterUrl,
  isAuthenticated,
  user,
}: AccountMenuProps) {
  const [open, setOpen] = useState(false);

  if (!isAuthenticated || !user) {
    return (
      <>
        <a href={registerUrl} className={styles.registerButton}>
          Register
        </a>
        <a href="/auth/login" className={styles.signInButton}>
          Sign in
        </a>
      </>
    );
  }

  return (
    <Dialog.Root open={open} onOpenChange={setOpen}>
      <Dialog.Trigger asChild>
        <button type="button" className={styles.accountButton} aria-label="Open account menu">
          <BpIcon name="user" size={16} />
          <span>{user.name}</span>
        </button>
      </Dialog.Trigger>
      <Dialog.Portal>
        <Dialog.Overlay className={styles.overlay} />
        <Dialog.Content className={styles.accountMenu}>
          <Dialog.Title className={styles.drawerTitle}>{user.name}</Dialog.Title>
          <Dialog.Description className={styles.drawerDescription}>{user.email}</Dialog.Description>
          <a href={accountCenterUrl} className="bp-button-secondary bp-button-block">
            Account center
          </a>
          <form action="/auth/logout" method="post">
            <button type="submit" className="bp-button bp-button-block">
              Sign out
            </button>
          </form>
          <Dialog.Close asChild>
            <button type="button" className="bp-button-link">
              Close
            </button>
          </Dialog.Close>
        </Dialog.Content>
      </Dialog.Portal>
    </Dialog.Root>
  );
}
