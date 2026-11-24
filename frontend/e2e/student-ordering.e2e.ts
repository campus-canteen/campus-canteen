import { expect, Page, test } from '@playwright/test';
import { createDish, freeMenuDates, publishMenu, runId, settings, signInAsManager, todaysMenu } from './support/api';
import { registerNewStudent } from './support/auth';
import { goTo } from './support/nav';
import { formatMenuDate } from '../src/app/core/time/canteen-time';

// The student's whole order lifecycle through the real UI and API (README §8.5): a new student registered on the page,
// a day picked, the cart capped at the
// portions left, a pickup window chosen, the order placed, the stock and window used up, a second order refused (R11),
// the order cancelled and its portions back (R8). It runs on a desktop and on a phone (playwright.config.ts).
test.describe('student ordering', () => {
  const dishCard = (page: Page, name: string) => page.locator('cc-product-card', { hasText: name });
  const chooseDay = async (page: Page, date: string) => page.getByRole('button', { name: formatMenuDate(date) }).click();

  test('order on an open day → confirmation, sold out, second order refused, cancel returns the portions', async ({ page, request }) => {
    await signInAsManager(request);
    const [date] = await freeMenuDates(request, 1);
    const soup = await createDish(request, `Tomato soup ${runId}`);
    const pasta = await createDish(request, `Pasta ${runId}`, 'Main', 20);
    await publishMenu(request, date, [soup.id, pasta.id], { portions: 2, capacity: 1 });

    await registerNewStudent(page);
    await chooseDay(page, date);
    await expect(dishCard(page, soup.name)).toContainText('2 left');
    await dishCard(page, soup.name).getByRole('button', { name: 'Add to cart' }).click();
    await dishCard(page, soup.name).getByRole('button', { name: 'Add to cart' }).click();
    await expect(dishCard(page, soup.name).getByRole('button')).toHaveText(/All portions in your cart/);
    await expect(dishCard(page, soup.name).getByRole('button')).toBeDisabled();
    await page.locator('cc-cart-panel').getByRole('button', { name: /^12:15/ }).click();
    await page.getByRole('button', { name: /Place pre-order/ }).click();

    await expect(page.getByText('Lunch is on its way.')).toBeVisible();
    await expect(page.getByText(`Pick it up ${formatMenuDate(date)}`)).toBeVisible();
    await expect(page.getByText('12:15', { exact: true })).toBeVisible();
    await expect(page).toHaveURL(/\/orders\/[0-9a-f-]{36}$/);

    await page.getByRole('link', { name: 'Back to menu' }).click();
    await chooseDay(page, date);
    await expect(dishCard(page, soup.name)).toContainText('Sold out');
    await dishCard(page, pasta.name).getByRole('button', { name: 'Add to cart' }).click();
    await expect(page.locator('cc-cart-panel').getByRole('button', { name: /^12:15/ })).toBeDisabled();
    await page.getByRole('button', { name: /Place pre-order/ }).click();
    await expect(page.getByText('You already have an order for this day.')).toBeVisible();

    await goTo(page, 'My orders');
    await expect(page).toHaveURL(/\/orders$/);
    const order = page.locator('article', { hasText: formatMenuDate(date) });
    await expect(order).toContainText(soup.name);
    await order.getByRole('button', { name: 'Cancel order' }).click();
    await expect(page.getByText('Its portions went back to the menu.')).toBeVisible();
    await expect(order).toContainText('Cancelled');
    await expect(order.getByRole('button', { name: 'Cancel order' })).toHaveCount(0);

    await page.getByRole('link', { name: 'Back to menu' }).click();
    await chooseDay(page, date);
    await expect(dishCard(page, soup.name)).toContainText('2 left');
  });

  test('today after the cutoff → marked closed, read-only', async ({ page, request }) => {
    await signInAsManager(request);
    const canteen = await settings(request);
    test.skip(!canteen.todayOrdersClosed, 'Today is still open on this API (the config of playwright.config.ts closes it).');
    const soup = await createDish(request, `Closed-day soup ${runId}`);
    await todaysMenu(request, canteen.today, soup.id);

    await registerNewStudent(page);
    await page.getByRole('button', { name: `Today, ${formatMenuDate(canteen.today)}` }).click();

    await expect(page.getByText(/Ordering for Today, .* closed at/)).toBeVisible();
    await expect(page.locator('cc-product-card').first().getByRole('button')).toBeDisabled();
  });
});
