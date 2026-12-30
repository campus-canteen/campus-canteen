import { expect, Page, test } from '@playwright/test';
import { expectNoA11yViolations } from './support/a11y';
import { createDish, freeMenuDates, publishMenu, runId, settings, signInAsManager, todaysMenu } from './support/api';
import { registerNewStudent } from './support/auth';
import { goTo, openTicket } from './support/nav';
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
    const soup = await createDish(request, `Tomato soup ${runId}`, 'Soup', 12.5, { description: 'With basil (SYNTHETIC)', allergens: ['Celery', 'Milk'] });
    const pasta = await createDish(request, `Pasta ${runId}`, 'Main', 20);
    // One portion each: a dish of one portion is one order's whole share (R29), so one order sells it out.
    await publishMenu(request, date, [soup.id, pasta.id], { portions: 1, capacity: 1 });
    const canteen = { cutoff: (await settings(request)).orderCutoffLocal.slice(0, 5) };

    await registerNewStudent(page);
    await chooseDay(page, date);
    await expect(dishCard(page, soup.name)).toContainText('1 left');
    // D49: each pan says what the canteen entered, and the note says once who entered it.
    await expect(dishCard(page, soup.name)).toContainText('With basil (SYNTHETIC)');
    await expect(dishCard(page, soup.name)).toContainText('Allergens: Milk, Celery'); // the list's order, not the order sent
    await expect(dishCard(page, pasta.name)).toContainText('No allergens listed');
    await expect(page.getByText('Allergens are entered by the canteen. If you have an allergy, check at the counter.')).toHaveCount(1);
    await expect(page.locator('[data-hero-portions]').getByText('of 2 portions left on this menu')).toBeVisible();
    await dishCard(page, soup.name).getByRole('button', { name: 'Add to cart' }).click();
    await expect(dishCard(page, soup.name).locator('[data-add]')).toHaveText(/All portions in your cart/);
    await expect(dishCard(page, soup.name).locator('[data-add]')).toBeDisabled();
    await openTicket(page);
    // On a desktop the menu's top strip says it, beside the ticket; on a phone the ticket page does.
    await expect(page.getByText(`Orders close at ${canteen.cutoff} on ${formatMenuDate(date)}.`)).toBeVisible();
    await page.locator('cc-cart-panel').getByRole('button', { name: /^12:15/ }).click();
    await page.getByRole('button', { name: /Place pre-order/ }).click();

    await expect(page.getByText('Lunch is on its way.')).toBeVisible();
    await expect(page.getByText(`Pick it up on ${formatMenuDate(date)}`)).toBeVisible();
    await expect(page.getByText('12:15', { exact: true })).toBeVisible();
    await expect(page).toHaveURL(/\/orders\/[0-9a-f-]{36}\?placed=1$/);
    await expect(page.locator('section[data-printed]')).toBeVisible();
    await expectNoA11yViolations(page, 'the order just placed, its ticket printed');

    await page.getByRole('link', { name: 'Back to menu' }).click();
    await chooseDay(page, date);
    await expect(dishCard(page, soup.name)).toContainText('Sold out');
    await expect(page.locator('[data-hero-portions]')).toContainText('1 dish sold out');
    await dishCard(page, pasta.name).getByRole('button', { name: 'Add to cart' }).click();
    await openTicket(page);
    await expect(page.locator('cc-cart-panel').getByRole('button', { name: /^12:15/ })).toBeDisabled();
    await page.getByRole('button', { name: /Place pre-order/ }).click();
    await expect(page.getByText('You already have an order for this day.')).toBeVisible();
    await expectNoA11yViolations(page, 'the ticket with the order refused');

    await goTo(page, 'My orders');
    await expect(page).toHaveURL(/\/orders$/);
    const order = page.getByRole('row').filter({ hasText: formatMenuDate(date) });
    await expect(order).toContainText(soup.name);
    await order.getByRole('button', { name: 'Cancel order' }).click();
    await expect(page.getByText('Its portions went back to the menu.')).toBeVisible();
    await expect(order).toContainText('Cancelled');
    await expect(order.getByRole('button', { name: 'Cancel order' })).toHaveCount(0);
    await expectNoA11yViolations(page, 'My orders after a cancel');

    await page.getByRole('link', { name: 'Back to menu' }).click();
    await chooseDay(page, date);
    await expect(dishCard(page, soup.name)).toContainText('1 left');
  });

  test('week page → a day with its dishes, then its order link opens the menu on that day', async ({ page, request }) => {
    await signInAsManager(request);
    const [date] = await freeMenuDates(request, 1);
    const soup = await createDish(request, `Week soup ${runId}`);
    await publishMenu(request, date, [soup.id], { portions: 3, capacity: 5 });

    await registerNewStudent(page);
    await goTo(page, 'Week');
    // A row per dish, a column per day (UI4): the dish's row says what is left on its one day.
    await expect(page.getByRole('columnheader', { name: formatMenuDate(date) })).toBeVisible();
    await expect(page.getByRole('row').filter({ hasText: soup.name })).toContainText('3 left');
    await expectNoA11yViolations(page, 'This week with a menu');
    await page.getByRole('link', { name: `Order for ${formatMenuDate(date)}` }).click();

    await expect(page.getByRole('heading', { level: 1 })).toHaveText(`Menu for ${formatMenuDate(date)}`);
    await expect(dishCard(page, soup.name)).toContainText('3 left');
  });

  test('today after the cutoff → marked closed, read-only', async ({ page, request }) => {
    await signInAsManager(request);
    const canteen = await settings(request);
    test.skip(!canteen.todayOrdersClosed, 'Today is still open on this API (the config of playwright.config.ts closes it).');
    const soup = await createDish(request, `Closed-day soup ${runId}`);
    await todaysMenu(request, canteen.today, soup.id);

    await registerNewStudent(page);
    await page.getByRole('button', { name: `Today, ${formatMenuDate(canteen.today)}` }).click();

    await expect(page.getByText(`Ordering closed at ${canteen.orderCutoffLocal.slice(0, 5)}.`).first()).toBeVisible();
    await expect(page.locator('cc-product-card').first().locator('[data-add]')).toBeDisabled();
    await expectNoA11yViolations(page, 'the menu of a closed day');
  });
});
