import { expect, Page, test } from '@playwright/test';
import { createDish, deleteMenu, freeMenuDates, publishMenu, runId, signInAsManager } from './support/api';
import { registerNewStudent } from './support/auth';
import { expectNoA11yViolations } from './support/a11y';
import { formatMenuDate } from '../src/app/core/time/canteen-time';

// Students hide dishes by allergen on the day's menu (D49, Sprint 7 item 4): a dish listing a chosen allergen is
// hidden, a dish with no allergens listed stays shown with "No allergens listed", the choice survives a reload, and
// "Show all" brings every dish back. The test gives its menu day back, so two runs on one database stay within the
// free-day budget. Desktop and phone.
test.describe('allergen filter', () => {
  let published = '';
  test.afterEach(async ({ request }) => {
    if (!published) return;
    await signInAsManager(request);
    await deleteMenu(request, published);
    published = '';
  });

  const dishCard = (page: Page, name: string) => page.locator('cc-product-card', { hasText: name });

  test('student hides dishes listing Milk → milk dish is hidden, survives reload, Show all brings both back', async ({ page, request }) => {
    await signInAsManager(request);
    const [date] = await freeMenuDates(request, 1);
    const pasta = await createDish(request, `Cream pasta ${runId}`, 'Main', 18, { allergens: ['Milk'] });
    const soup = await createDish(request, `Plain soup ${runId}`, 'Soup', 12.5);
    await publishMenu(request, date, [pasta.id, soup.id], { portions: 5, capacity: 5 });
    published = date;

    await registerNewStudent(page);
    await page.getByRole('button', { name: formatMenuDate(date) }).click();
    await expect(dishCard(page, pasta.name)).toBeVisible();
    await expect(dishCard(page, soup.name)).toBeVisible();

    await page.getByRole('button', { name: 'Hide dishes with…', exact: true }).click();
    await page.getByLabel('Milk', { exact: true }).check();

    await expect(dishCard(page, pasta.name)).toHaveCount(0);
    await expect(dishCard(page, soup.name)).toBeVisible();
    await expect(dishCard(page, soup.name)).toContainText('No allergens listed');
    await expect(page.getByText('1 dish hidden', { exact: true })).toBeVisible();
    await expectNoA11yViolations(page, 'the menu with the allergen filter open');

    await page.reload();
    await page.getByRole('button', { name: formatMenuDate(date) }).click();

    await expect(dishCard(page, pasta.name)).toHaveCount(0);
    await expect(dishCard(page, soup.name)).toBeVisible();
    await expect(dishCard(page, soup.name)).toContainText('No allergens listed');
    await expect(page.locator('[data-filter-count]')).toHaveText('1');

    await page.getByRole('button', { name: 'Show all', exact: true }).click();

    await expect(dishCard(page, pasta.name)).toBeVisible();
    await expect(dishCard(page, soup.name)).toBeVisible();
    await expect(page.getByText('1 dish hidden', { exact: true })).toHaveCount(0);
  });
});
