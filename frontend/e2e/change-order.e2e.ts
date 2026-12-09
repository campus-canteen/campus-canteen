import { expect, Page, test } from '@playwright/test';
import { expectNoA11yViolations } from './support/a11y';
import { createDish, deleteMenu, freeMenuDates, publishMenu, runId, signInAsManager } from './support/api';
import { registerNewStudent } from './support/auth';
import { goTo, openTicket } from './support/nav';
import { formatMenuDate } from '../src/app/core/time/canteen-time';

// A student changes a placed order (R20, UC-20) through the real UI and API: placed, opened with Change order on its
// page, a dish added back and another added, the window moved (the order's own window not full for it), saved; the
// order's page and My orders show the change. The test cancels the order at the end and gives its menu day back, so
// two runs on one database stay within the free days (frontend-testing skill). Desktop and phone.
test.describe('change order', () => {
  let published = '';
  test.afterEach(async ({ request }) => {
    if (!published) return;
    await signInAsManager(request);
    await deleteMenu(request, published);
    published = '';
  });

  const dishCard = (page: Page, name: string) => page.locator('cc-product-card', { hasText: name });
  const ticket = (page: Page) => page.locator('cc-cart-panel');

  test('place an order, change its dishes and window → the order page and My orders show the change', async ({ page, request }) => {
    await signInAsManager(request);
    const [date] = await freeMenuDates(request, 1);
    const soup = await createDish(request, `Change soup ${runId}`);
    const pasta = await createDish(request, `Change pasta ${runId}`, 'Main', 20);
    await publishMenu(request, date, [soup.id, pasta.id], { portions: 10, capacity: 1 });
    published = date;

    await registerNewStudent(page);
    await page.getByRole('button', { name: formatMenuDate(date) }).click();
    await dishCard(page, soup.name).getByRole('button', { name: 'Add to cart' }).click();
    await openTicket(page);
    await expect(ticket(page).getByRole('button', { name: /^12:00/ })).toHaveAttribute('aria-pressed', 'true');
    await page.getByRole('button', { name: /Place pre-order/ }).click();
    await expect(page.getByText('Lunch is on its way.')).toBeVisible();

    await page.getByRole('link', { name: 'Change order' }).click();
    await expect(page.getByRole('heading', { level: 1 })).toHaveText(`Menu for ${formatMenuDate(date)}`);
    await expect(dishCard(page, soup.name)).toContainText('9 left');
    await dishCard(page, soup.name).getByRole('button', { name: 'Add to cart' }).click();
    await dishCard(page, pasta.name).getByRole('button', { name: 'Add to cart' }).click();
    await openTicket(page);
    await expect(ticket(page).getByText(/^Changing order #/)).toBeVisible();
    await expect(ticket(page).getByRole('button', { name: /^12:00/ })).toBeEnabled();
    await expectNoA11yViolations(page, 'the ticket while an order is changed');
    await ticket(page).getByRole('button', { name: /^12:15/ }).click();
    await page.getByRole('button', { name: 'Save changes' }).click();

    await expect(page.getByText('Order changed.')).toBeVisible();
    await expect(page).toHaveURL(/\/orders\/[0-9a-f-]{36}\?changed=1$/);
    await expect(page.getByText('12:15', { exact: true })).toBeVisible();
    await expect(page.getByRole('list', { name: 'Dishes' })).toContainText(`2 × ${soup.name}`);
    await expect(page.getByRole('list', { name: 'Dishes' })).toContainText(`1 × ${pasta.name}`);
    await expectNoA11yViolations(page, 'the order page after a change');

    await goTo(page, 'My orders');
    const order = page.getByRole('row').filter({ hasText: formatMenuDate(date) });
    await expect(order).toContainText('12:15');
    await expect(order).toContainText(`2 × ${soup.name}`);
    await expect(order).toContainText(`1 × ${pasta.name}`);
    await order.getByRole('button', { name: 'Cancel order' }).click();
    await expect(order).toContainText('Cancelled');
  });
});
