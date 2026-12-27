import { expect, test } from '@playwright/test';

test.describe('User web sign-in shell', () => {
  test('sends anonymous account visits to Identity Server and exposes Sign in', async ({
    page,
  }) => {
    await page.goto('/');
    await expect(page.getByRole('link', { name: 'Sign in' }).first()).toHaveAttribute(
      'href',
      '/auth/login',
    );

    await page.goto('/me/bookmarks');
    await expect(page).toHaveURL(/\/user\/account\/login|\/connect\/authorize/);

    await page.goto('/auth/login?returnUrl=/me/bookmarks');
    await expect(page).toHaveURL(/\/user\/account\/login|\/connect\/authorize/);
  });
});
