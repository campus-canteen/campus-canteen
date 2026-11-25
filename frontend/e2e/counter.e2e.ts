import { expect, test } from '@playwright/test';
import { createDish, runId, settings, signInAsManager, staff, todaysMenu } from './support/api';
import { signInThroughPage } from './support/auth';
import { formatMenuDate } from '../src/app/core/time/canteen-time';

// The counter's page through the real UI and API (README §8.5, UC-19), on a tablet (the counter's device), a phone and
// a desktop. The e2e API closes today at 00:00 (playwright.config.ts), and the API hands out an order only on its own
// day, so no order for today can exist here: the test checks what the counter shows for today's menu without orders.
// Handing out and marking no-shows are covered by the page's specs (README §11).
test.describe('counter', () => {
  test('counter staff sign in → today\'s orders, none for today\'s menu, and Refresh asks again', async ({ page, request }) => {
    await signInAsManager(request);
    const canteen = await settings(request);
    test.skip(!canteen.todayOrdersClosed, 'Today is still open on this API (the config of playwright.config.ts closes it).');
    const soup = await createDish(request, `Counter soup ${runId}`);
    await todaysMenu(request, canteen.today, soup.id);

    await signInThroughPage(page, 'staff', staff.counter);

    await expect(page).toHaveURL(/\/counter$/);
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Counter');
    await expect(page.getByRole('main')).toContainText(formatMenuDate(canteen.today));
    await expect(page.getByText('No orders for today yet.')).toBeVisible();
    await expect(page.getByText('Ordering for today has closed, and nobody ordered.')).toBeVisible();

    await page.getByRole('button', { name: 'Refresh' }).click();

    await expect(page.getByRole('button', { name: 'Refresh' })).toBeEnabled();
    await expect(page.getByText('No orders for today yet.')).toBeVisible();
  });
});
