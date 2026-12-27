import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import { MobileNavDrawer } from '@/components/layout/mobile-nav-drawer';
import { MOCK_CATEGORIES } from '@/mocks/blog-fixtures';
import { StoreProvider } from '@/store/store-provider';

describe('MobileNavDrawer', () => {
  it('opens and closes through Redux state and exposes navigation and auth controls', async () => {
    const user = userEvent.setup();

    render(
      <StoreProvider>
        <MobileNavDrawer
          categories={MOCK_CATEGORIES}
          registerUrl="http://localhost:5100/user/account/register"
          accountCenterUrl="http://localhost:5100/user/account/manage"
          isAuthenticated={false}
          user={null}
        />
      </StoreProvider>,
    );

    await user.click(screen.getByRole('button', { name: /open navigation menu/i }));

    expect(screen.getByRole('dialog', { name: 'Blogopedia' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: /distributed systems/i })).toHaveAttribute(
      'href',
      '/categories/distributed-systems',
    );

    const registerLink = screen.getByRole('link', { name: 'Register' });
    expect(registerLink).toHaveAttribute('href', 'http://localhost:5100/user/account/register');

    const signInLink = screen.getByRole('link', { name: /sign in/i });
    expect(signInLink).toHaveAttribute('href', '/auth/login');

    await user.click(screen.getByRole('button', { name: /close menu/i }));
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  });

  it('shows the account center and sign out when a session is present', async () => {
    const user = userEvent.setup();

    render(
      <StoreProvider>
        <MobileNavDrawer
          categories={MOCK_CATEGORIES}
          registerUrl="http://localhost:5100/user/account/register"
          accountCenterUrl="http://localhost:5100/user/account/manage"
          isAuthenticated
          user={{
            sub: 'user-1',
            name: 'Ada',
            email: 'ada@blogopedia.test',
            roles: ['USER'],
          }}
        />
      </StoreProvider>,
    );

    await user.click(screen.getByRole('button', { name: /open navigation menu/i }));
    expect(screen.getByText('Signed in as Ada')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Account center' })).toHaveAttribute(
      'href',
      'http://localhost:5100/user/account/manage',
    );
    expect(screen.getByRole('button', { name: 'Sign out' })).toBeInTheDocument();
  });
});
