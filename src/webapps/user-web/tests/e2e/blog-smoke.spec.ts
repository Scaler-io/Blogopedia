import { expect, test } from '@playwright/test';

test.describe('Blogopedia User web boilerplate smoke flow', () => {
  test('walks home, post detail, category archive, search, and health endpoint', async ({
    page,
    request,
  }) => {
    const healthResponse = await request.get('/api/health');
    expect(healthResponse.ok()).toBe(true);
    await expect(healthResponse.json()).resolves.toMatchObject({
      status: 'Healthy',
      service: 'Blogopedia.UserWeb',
    });

    await page.goto('/');
    await expect(
      page.getByRole('heading', {
        level: 1,
        name: 'Practical architecture, security, and frontend craft',
      }),
    ).toBeVisible();
    await expect(page.locator('link[rel="canonical"]')).toHaveAttribute(
      'href',
      new RegExp(`^${new URL(page.url()).origin}`),
    );

    await page
      .getByRole('link', { name: 'Keeping tokens off the browser with a Next.js BFF' })
      .first()
      .click();

    await expect(page).toHaveURL(/\/posts\/keeping-tokens-off-the-browser-with-a-nextjs-bff$/);
    await expect(
      page.getByRole('heading', {
        level: 1,
        name: 'Keeping tokens off the browser with a Next.js BFF',
      }),
    ).toBeVisible();
    await expect(page.getByRole('heading', { name: 'No comments yet' })).toBeVisible();
    await expect(
      page.getByRole('link', { name: 'All articles' }).locator('visible=true'),
    ).toHaveCount(1);
    await expect(page.getByText(/\d+ min read/).locator('visible=true')).toHaveCount(1);

    await page.locator('a[href="/categories/platform-security"]:visible').first().click();

    await expect(page).toHaveURL(/\/categories\/platform-security$/);
    await expect(page.getByRole('heading', { level: 1, name: 'Platform Security' })).toBeVisible();

    await page.goto('/search');
    await page.getByLabel('Search published articles').fill('Elasticsearch');
    await page.getByRole('button', { name: 'Search', exact: true }).click();

    await expect(page).toHaveURL(/\/search\?q=Elasticsearch/);
    await expect(
      page.getByRole('link', {
        name: 'Indexing published posts into Elasticsearch with workers',
      }),
    ).toBeVisible();
  });
});
