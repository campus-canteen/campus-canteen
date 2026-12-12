import { expect, test } from '@playwright/test';
import { expectNoA11yViolations } from './support/a11y';
import { fakeCamera, ticketSvg } from './support/camera';
import { createDish, deleteMenu, freeMenuDates, publishMenu, runId, signInAsManager, staff } from './support/api';
import { registerNewStudent, signInThroughPage, signOut } from './support/auth';
import { goTo, openTicket } from './support/nav';
import { formatMenuDate } from '../src/app/core/time/canteen-time';

// The QR code on the ticket and the counter's scan (D64) through the real UI and API. The e2e API closes today at
// 00:00 (playwright.config.ts), so no order for today can exist here: the student orders for a later day, and the
// counter, reading that ticket through the camera, says it is not one of today's orders. Finding today's order and its
// row is covered by the counter page's specs and by the late run (e2e-late/rate-a-dish.e2e.ts). The order is cancelled and its menu day given back, so two runs on one
// database stay within the free days. Desktop, phone and tablet (the counter's device).
test.describe('QR ticket', () => {
  let published = '';
  test.afterEach(async ({ request }) => {
    if (!published) return;
    await signInAsManager(request);
    await deleteMenu(request, published);
    published = '';
  });

  test('a placed order\'s ticket shows its QR code → the counter scans it with the camera and says it is not today\'s', async ({ page, request }) => {
    await signInAsManager(request);
    const [date] = await freeMenuDates(request, 1);
    const soup = await createDish(request, `QR soup ${runId}`);
    await publishMenu(request, date, [soup.id], { portions: 5, capacity: 5 });
    published = date;

    await registerNewStudent(page);
    await page.getByRole('button', { name: formatMenuDate(date) }).click();
    await page.locator('cc-product-card', { hasText: soup.name }).getByRole('button', { name: 'Add to cart' }).click();
    await openTicket(page);
    await page.getByRole('button', { name: /Place pre-order/ }).click();
    await expect(page.getByText('Lunch is on its way.')).toBeVisible();
    const qr = page.getByRole('img', { name: /^QR code of order #[0-9A-F]{6}$/ });
    await expect(qr).toBeVisible();
    await expect(page.getByText('Show this code at the counter: staff scan it to find your order.')).toBeVisible();
    await expectNoA11yViolations(page, 'the order page with its QR code');
    const svg = await ticketSvg(qr);

    await goTo(page, 'My orders');
    const order = page.getByRole('row').filter({ hasText: formatMenuDate(date) });
    await order.getByRole('button', { name: 'Cancel order' }).click();
    await expect(order).toContainText('Cancelled');
    await signOut(page, 'student');

    await page.context().addInitScript(fakeCamera, svg);
    await signInThroughPage(page, 'staff', staff.counter);
    await expect(page).toHaveURL(/\/counter$/);
    await page.getByRole('button', { name: 'Scan ticket' }).click();

    await expect(page.getByRole('alert').filter({ hasText: 'This ticket is not one of today’s orders.' })).toBeVisible();
    await expect(page.getByRole('dialog', { name: 'Scan a ticket' })).toBeHidden();
    await expectNoA11yViolations(page, 'the counter after a scan refused');
  });
});
