import { expect, test } from '@playwright/test';
import { expectNoA11yViolations } from './support/a11y';
import { createDish, deleteMenu, freeMenuDates, publishMenu, runId, signInAsManager, staff } from './support/api';
import { registerNewStudent, signInThroughPage, signOut } from './support/auth';
import { goTo, openTicket } from './support/nav';
import { formatMenuDate } from '../src/app/core/time/canteen-time';

/**
 * Stands in for the camera (runs in the page before the app): `getUserMedia` answers with a canvas's stream that shows
 * the ticket's QR code on white, as a phone held up to the counter's camera would. Everything after it is real: the
 * video, the frames drawn and read, jsQR, the page.
 */
function fakeCamera(svg: string): void {
  const start = async (): Promise<MediaStream> => {
    const image = new Image();
    image.src = `data:image/svg+xml;charset=utf-8,${encodeURIComponent(svg)}`;
    await image.decode();
    const canvas = document.createElement('canvas');
    canvas.width = 480;
    canvas.height = 360;
    const context = canvas.getContext('2d')!;
    const draw = () => {
      context.fillStyle = 'white';
      context.fillRect(0, 0, canvas.width, canvas.height);
      context.drawImage(image, 120, 60, 240, 240);
    };
    draw();
    setInterval(draw, 100);
    return canvas.captureStream(10);
  };
  Object.defineProperty(navigator, 'mediaDevices', { value: { getUserMedia: start }, configurable: true });
}

// The QR code on the ticket and the counter's scan (D64) through the real UI and API. The e2e API closes today at
// 00:00 (playwright.config.ts), so no order for today can exist here: the student orders for a later day, and the
// counter, reading that ticket through the camera, says it is not one of today's orders. Finding today's order and its
// row is covered by the counter page's specs. The order is cancelled and its menu day given back, so two runs on one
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
    // The code as a picture of its own: the page colours it by class, so its colours are written into the copy.
    const svg = await qr.evaluate(element => {
      const copy = element.cloneNode(true) as SVGElement;
      copy.setAttribute('xmlns', 'http://www.w3.org/2000/svg');
      const parts = element.querySelectorAll('rect, path');
      copy.querySelectorAll('rect, path').forEach((part, index) => part.setAttribute('fill', getComputedStyle(parts[index]).fill));
      return copy.outerHTML;
    });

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
