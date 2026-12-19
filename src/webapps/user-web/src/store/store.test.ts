import { describe, expect, it } from 'vitest';
import {
  clearSession,
  selectHasPermission,
  selectIsAuthenticated,
  setSession,
} from '@/store/slices/session-slice';
import { selectMobileNavOpen, toggleMobileNav } from '@/store/slices/ui-slice';
import { makeStore } from '@/store/store';

describe('makeStore', () => {
  it('isolates state across store instances and evaluates permission selectors', () => {
    const firstStore = makeStore({
      session: {
        isAuthenticated: true,
        user: {
          sub: 'user-1',
          name: 'Claire Bennett',
          email: 'claire@blogopedia.dev',
          roles: ['Content-Creator'],
        },
        permissions: ['post:create', 'post:read-own'],
      },
    });

    const secondStore = makeStore();

    expect(selectIsAuthenticated(firstStore.getState())).toBe(true);
    expect(selectHasPermission(firstStore.getState(), 'post:create')).toBe(true);
    expect(selectHasPermission(firstStore.getState(), 'post:publish')).toBe(false);

    expect(selectIsAuthenticated(secondStore.getState())).toBe(false);

    secondStore.dispatch(toggleMobileNav());
    expect(selectMobileNavOpen(secondStore.getState())).toBe(true);
    expect(selectMobileNavOpen(firstStore.getState())).toBe(false);

    firstStore.dispatch(clearSession());
    expect(selectIsAuthenticated(firstStore.getState())).toBe(false);

    secondStore.dispatch(
      setSession({
        isAuthenticated: true,
        user: { sub: 'user-2', name: 'Reader', email: 'reader@blogopedia.dev', roles: ['USER'] },
        permissions: ['comment:create'],
      }),
    );
    expect(selectHasPermission(secondStore.getState(), 'comment:create')).toBe(true);
  });
});
