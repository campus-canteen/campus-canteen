import { expect, Page, test } from '@playwright/test';
import { expectNoA11yViolations } from './support/a11y';
import { createDish, deleteMenu, freeMenuDates, publishMenu, runId, signInAsManager } from './support/api';
import { registerNewStudent } from './support/auth';
import { goTo, openTicket } from './support/nav';
import { formatMenuDate } from '../src/app/core/time/canteen-time';

// A student orders a past order again (Sprint 9 item 1) through the real UI and API: an order placed, then cancelled in
// My orders, whose Order again opens the menu with the order's dishes on the ticket of its day (the cart's day, open
// and free of an order now) and a sentence saying so; the ticket is saved as any cart (route 36). The test gives its menu
// day back, so two runs on one database stay within the free days (frontend-testing skill). Desktop and phone.
test.describe('order again', () => {
  let published = '';
  test.afterEach(async ({ request }) => {
    if (!published) return;
    await signInAsManager(request);
    await deleteMenu(request, published);
    published = '';
  });

  const dishCard = (page: Page, name: string) => page.locator('cc-product-card', { hasText: name });

  test('cancel an order, then Order again in My orders → the menu holds its dishes on the ticket and says so', async ({ page, request }) => {
    await signInAsManager(request);
    const [date] = await freeMenuDates(request, 1);
    const soup = await createDish(request, `Again soup ${runId}`);
    const pasta = await createDish(request, `Again pasta ${runId}`, 'Main', 20);
    await publishMenu(request, date, [soup.id, pasta.id], { portions: 10, capacity: 5 });
    published = date;

    await registerNewStudent(page);
    await page.getByRole('button', { name: formatMenuDate(date) }).click();
    await dishCard(page, soup.name).getByRole('button', { name: 'Add to cart' }).click();
    await dishCard(page, pasta.name).getByRole('button', { name: 'Add to cart' }).click();
    await openTicket(page);
    await page.getByRole('button', { name: /Place pre-order/ }).click();
    await expect(page.getByText('Lunch is on its way.')).toBeVisible();

    await goTo(page, 'My orders');
    const order = page.getByRole('row').filter({ hasText: formatMenuDate(date) });
    await order.getByRole('button', { name: 'Cancel order' }).click();
    await expect(order).toContainText('Cancelled');
    await order.getByRole('link', { name: 'Order again' }).click();

    await expect(page.getByRole('heading', { level: 1 })).toHaveText(`Menu for ${formatMenuDate(date)}`);
    const notice = page.locator('[data-again-notice]');
    await expect(notice).toHaveText(`The dishes of your order of ${formatMenuDate(date)} are on your ticket for ${formatMenuDate(date)} – check them and choose a pickup window.`);
    await expectNoA11yViolations(page, 'the menu after Order again');
    await openTicket(page);
    const ticket = page.locator('cc-cart-panel');
    await expect(ticket).toContainText(soup.name);
    await expect(ticket).toContainText(pasta.name);
  });
});
