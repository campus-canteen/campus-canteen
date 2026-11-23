import { expect, Page, test } from '@playwright/test';
import { freeMenuDates, runId, signInAsManager } from './support/api';
import { formatMenuDate } from '../src/app/core/time/canteen-time';

// The publisher's flow through the real UI and API (README §8.5): dishes created, a duplicate name refused (R12), a menu
// published and refused the second time (R9), its report, and the student seeing it without a page reload. The forecast
// (UC-10) answers from the API's history: on a fresh database there is none, so either outcome is accepted. The
// browser is signed in as the manager, who may also read the student's menu (D42: every role reads menus).
test.describe('publisher', () => {
  const switchTo = async (page: Page, role: 'Student' | 'Publisher') => {
    await page.getByRole('button', { name: /workspace/i }).click();
    await page.getByRole('button', { name: role, exact: true }).click();
  };
  const createDish = async (page: Page, name: string, category: string, price: string) => {
    await page.getByPlaceholder('e.g. Chicken schnitzel').fill(name);
    await page.getByPlaceholder('Main, Soup, Dessert...').fill(category);
    await page.getByLabel('Price (RON)').fill(price);
    await page.getByRole('button', { name: 'Create dish' }).click();
  };

  test('create dishes, publish a menu, read its report → the student sees the menu at once', async ({ page, request }) => {
    await signInAsManager(request);
    await signInAsManager(page.request);
    const [date] = await freeMenuDates(request, 1);
    const soup = `Publisher soup ${runId}`;

    await page.goto('/');
    await switchTo(page, 'Publisher');
    await expect(page.getByText('Forecast for the next working days')).toBeVisible();
    await expect(page.getByText(/Not enough order history for a forecast yet|working days of history/)).toBeVisible();
    await createDish(page, soup, 'Soup', '12.5');
    await expect(page.getByText(`${soup} created and selected for the next menu.`)).toBeVisible();
    await createDish(page, soup.toUpperCase(), 'Soup', '10');
    await expect(page.getByText('A dish with this name already exists.')).toBeVisible();
    await expect(page.getByText('created and selected for the next menu.')).toHaveCount(0);

    await page.getByLabel('Menu date').fill(date);
    await page.getByLabel('Portions per dish').fill('3');
    await page.getByRole('button', { name: /Publish daily menu/ }).click();
    await expect(page.getByText(`Daily menu for ${formatMenuDate(date)} published`)).toBeVisible();
    await page.getByRole('button', { name: /Publish daily menu/ }).click();
    await expect(page.getByText('A menu is already published for this date.')).toBeVisible();

    await page.getByLabel('Report date').fill(date);
    await page.getByRole('button', { name: 'Generate report' }).click();
    const row = page.getByRole('row', { name: new RegExp(soup) });
    await expect(row).toBeVisible();
    await expect(row.getByRole('cell')).toHaveText([soup, '3', '3', '0', '0', '0', '0']);

    await switchTo(page, 'Student');
    await page.getByRole('button', { name: formatMenuDate(date) }).click();
    await expect(page.locator('cc-product-card', { hasText: soup })).toContainText('3 left');
  });
});
