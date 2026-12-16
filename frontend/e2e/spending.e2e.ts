import { expect, Page, test } from '@playwright/test';
import { expectNoA11yViolations } from './support/a11y';
import { createDish, deleteMenu, freeMenuDates, publishMenu, runId, settings, signInAsManager, topUpWallet } from './support/api';
import { registerNewStudent } from './support/auth';
import { goTo, openTicket } from './support/nav';
import { formatMenuDate, formatMonth, lastMonths } from '../src/app/core/time/canteen-time';

// The student's spending (UC-40, R38, route 55) through the real UI and API: a new student, topped up at the counter
// (through the API: the counter's own page is the wallet flow's), pays an order from the wallet, opens Spending from the
// Wallet page and finds the amount in the tiles, in the order's month and beside the dish; once the order is cancelled
// the same period is empty again. An order counts on its menu date, and today is closed in these tests, so the order's
// day is after the To the page opens on: the test moves To to the menu date. It cancels its order and gives its menu day
// back (frontend-testing skill). Desktop and phone.
test.describe('spending', () => {
  let published = '';
  test.afterEach(async ({ request }) => {
    if (!published) return;
    await signInAsManager(request);
    await deleteMenu(request, published);
    published = '';
  });

  const period = (page: Page) => page.locator('form[data-spending-period]');
  const tile = (page: Page, which: 'total' | 'orders' | 'average') => page.locator(`[data-kpi="${which}"] [data-kpi-value]`);
  const emptyBox = (page: Page) => page.locator('[data-empty-spending]');

  /**
   * Asks for the period up to `to` and waits for the API's answer to be on the page: the button is *Loading* until then.
   * It only waits (aria-disabled), so the focus the press gave it is still on it afterwards, ready for the next period.
   */
  async function showUpTo(page: Page, to: string): Promise<void> {
    await period(page).getByLabel('To', { exact: true }).fill(to);
    const answered = page.waitForResponse(response => response.url().includes('/api/v1/me/spending') && response.url().includes(`to=${to}`));
    await period(page).getByRole('button', { name: 'Show spending' }).click();
    expect((await answered).status(), `GET /api/v1/me/spending up to ${to}`).toBe(200);
    await expect(period(page).getByRole('button', { name: 'Show spending' })).toBeEnabled();
    await expect(period(page).getByRole('button', { name: 'Show spending' })).toBeFocused();
  }

  test('pay an order from the wallet and open Spending from the Wallet page → the amount in the tiles, the month and the dish; nothing once it is cancelled', async ({ page, request }) => {
    await signInAsManager(request);
    const { today } = await settings(request);
    const [date] = await freeMenuDates(request, 1);
    const soup = await createDish(request, `Spending soup ${runId}`, 'Soup', 12.5);
    await publishMenu(request, date, [soup.id], { portions: 10, capacity: 5 });
    published = date;
    const month = date.slice(0, 7);

    const student = await registerNewStudent(page);
    await topUpWallet(request, student.email, 20);
    await goTo(page, 'Wallet');
    await expect(page.locator('[data-balance]')).toContainText('20.00 RON');
    await goTo(page, 'Menu');
    await page.getByRole('button', { name: formatMenuDate(date) }).click();
    await page.locator('cc-product-card', { hasText: soup.name }).getByRole('button', { name: 'Add to cart' }).click();
    await openTicket(page);
    await page.locator('cc-cart-panel').getByRole('radio', { name: 'My wallet' }).check();
    await page.getByRole('button', { name: /Place pre-order/ }).click();
    await expect(page.getByText('Lunch is on its way.')).toBeVisible();

    // The page opens on the last six months up to the canteen's today: the order's day is later, so nothing is paid yet,
    // though the Wallet page just showed the payment; the empty box says why and what to move.
    await goTo(page, 'Wallet');
    await expect(page.locator('[data-balance]')).toContainText('7.50 RON');
    await page.locator('[data-balance]').getByRole('link', { name: 'See what you spent' }).click();
    await expect(page).toHaveURL(/\/spending$/);
    await expect(page).toHaveTitle('Spending | CampusCanteen');
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Spending');
    await expect(period(page).getByLabel('From', { exact: true })).toHaveValue(lastMonths(today, 6).from);
    await expect(period(page).getByLabel('To', { exact: true })).toHaveValue(today);
    await expect(emptyBox(page)).toContainText('Nothing paid in this period.');
    await expect(emptyBox(page)).toContainText('A lunch ordered for a later day counts on that day: move the last day forward to see it.');
    await expectNoA11yViolations(page, 'Spending with nothing paid');

    await showUpTo(page, date);
    await expect(tile(page, 'total')).toHaveText('12.50 RON');
    await expect(tile(page, 'orders')).toHaveText('1');
    await expect(tile(page, 'average')).toHaveText('12.50 RON');
    await expect(emptyBox(page)).toHaveCount(0);
    await expect(page.locator('[data-spending-sentence]')).toHaveText('12.50 RON paid: 12.50 RON from your wallet and 0.00 RON at the counter.');

    // The months oldest first, from the period's first to the order's; the order's month has the money, by wallet.
    const months = page.locator('table[data-months] tbody tr');
    await expect(months.first()).toHaveAttribute('data-month', lastMonths(today, 6).from.slice(0, 7));
    await expect(months.last()).toHaveAttribute('data-month', month);
    const paidIn = page.locator(`table[data-months] tr[data-month="${month}"]`);
    await expect(paidIn.getByRole('cell').first()).toHaveText(formatMonth(month));
    await expect(paidIn.locator('[data-money="total"]')).toHaveText('12.50 RON');
    await expect(paidIn.locator('[data-money="wallet"]')).toHaveText('12.50 RON');
    await expect(paidIn.locator('[data-money="atCounter"]')).toHaveText('0.00 RON');
    await expect(paidIn.locator('[data-orders]')).toHaveText('1');

    const dish = page.locator(`table[data-top-dishes] tr[data-dish="${soup.id}"]`);
    await expect(page.locator('table[data-top-dishes] tbody tr')).toHaveCount(1);
    await expect(dish.getByRole('cell').first()).toHaveText(soup.name);
    await expect(dish.locator('[data-portions]')).toHaveText('1');
    await expect(dish.locator('[data-money="amount"]')).toHaveText('12.50 RON');

    // The chart says the table's numbers, and Show as (D54) draws them again as the month's total.
    const chart = page.locator('section[data-spending-months]');
    const drawing = chart.locator('cc-chart [role="img"]');
    await expect(chart.getByRole('radio', { name: 'Stacked', exact: true })).toHaveAttribute('aria-checked', 'true');
    await expect(drawing).toHaveAttribute('aria-label', /^Paid per month: /);
    expect(await drawing.getAttribute('aria-label')).toContain(`${formatMonth(month)}: by wallet 12.5, at the counter 0.`);
    await expectNoA11yViolations(page, 'Spending with an order paid from the wallet');
    // Side by side keeps the months down the side, so each month has its name beside its bars at every width (as
    // columns, a phone named two of six).
    await chart.getByRole('radio', { name: 'Side by side', exact: true }).click();
    await expect(chart.getByRole('radio', { name: 'Side by side', exact: true })).toHaveAttribute('aria-checked', 'true');
    for (const name of await months.locator('td:first-child').allTextContents()) {
      await expect(chart.locator('cc-chart svg').getByText(name, { exact: true }), `${name} beside its bars`).toBeVisible();
    }
    await chart.getByRole('radio', { name: 'Line', exact: true }).click();
    await expect(chart.getByRole('radio', { name: 'Line', exact: true })).toHaveAttribute('aria-checked', 'true');
    await expect(drawing).toHaveAttribute('aria-label', /: total 12\.5\.$/);

    // A cancelled order paid nothing (R38): the refund is in the wallet and the same period is empty, the form still there.
    await goTo(page, 'My orders');
    await page.getByRole('row').filter({ hasText: formatMenuDate(date) }).getByRole('button', { name: 'Cancel order' }).click();
    await expect(page.getByText('its money to your wallet')).toBeVisible();
    await goTo(page, 'Me');
    await page.getByRole('main').getByRole('link', { name: /^Spending/ }).click();
    await expect(page).toHaveURL(/\/spending$/);
    await expect(period(page).getByLabel('To', { exact: true })).toHaveValue(today);
    await showUpTo(page, date);
    await expect(emptyBox(page)).toContainText('Nothing paid in this period.');
    await expect(page.locator('[data-kpi]')).toHaveCount(0);
    await expect(page.locator('section[data-spending-months]')).toHaveCount(0);
    await expect(period(page).getByLabel('To', { exact: true })).toHaveValue(date);
  });
});
