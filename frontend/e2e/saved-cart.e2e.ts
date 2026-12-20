import { expect, Page, test } from '@playwright/test';
import { createDish, deleteMenu, freeMenuDates, publishMenu, runId, signInAsManager } from './support/api';
import { registerNewStudent, signInThroughPage, signOut } from './support/auth';
import { openTicket } from './support/nav';
import { expectNoA11yViolations } from './support/a11y';
import { formatMenuDate } from '../src/app/core/time/canteen-time';

// The cart is the API's (D60, R28): a student fills a cart for a day and chooses a window, signs out at once (a change
// still waiting to be saved goes before the sign-out), signs in again in a new visit and finds the same dishes and
// window. The test gives its menu day back, so two runs on one database stay within the free days (frontend-testing
// skill). Desktop and phone.
test.describe('saved cart', () => {
  let published = '';
  test.afterEach(async ({ request }) => {
    if (!published) return;
    await signInAsManager(request);
    await deleteMenu(request, published);
    published = '';
  });

  const dishCard = (page: Page, name: string) => page.locator('cc-product-card', { hasText: name });
  const ticket = (page: Page) => page.locator('cc-cart-panel');
  const chooseDay = async (page: Page, date: string) => page.getByRole('button', { name: formatMenuDate(date) }).click();

  test('fill a cart, sign out, sign in again → the same dishes and window are on the ticket', async ({ page, request }) => {
    await signInAsManager(request);
    const [date] = await freeMenuDates(request, 1);
    const soup = await createDish(request, `Cart soup ${runId}`);
    const pasta = await createDish(request, `Cart pasta ${runId}`, 'Main', 20);
    await publishMenu(request, date, [soup.id, pasta.id], { portions: 10, capacity: 5 });
    published = date;

    const student = await registerNewStudent(page);
    await chooseDay(page, date);
    await dishCard(page, soup.name).getByRole('button', { name: 'Add to cart' }).click();
    await dishCard(page, soup.name).getByRole('button', { name: 'Add to cart' }).click();
    // 10 portions cooked: one order takes at most 2 (R29, the API's maxPerOrder), though 8 are left.
    await expect(dishCard(page, soup.name).locator('[data-add]')).toHaveText(/At most 2 per order/);
    await expect(dishCard(page, soup.name).locator('[data-add]')).toBeDisabled();
    await expectNoA11yViolations(page, 'the menu with a dish at its share');
    await dishCard(page, pasta.name).getByRole('button', { name: 'Add to cart' }).click();
    await openTicket(page);
    await ticket(page).getByRole('button', { name: /^12:15/ }).click();
    await expectNoA11yViolations(page, 'the ticket with dishes and a window');
    await signOut(page, 'student');

    await signInThroughPage(page, 'student', student);
    await expect(page).toHaveURL(/\/$/);
    await chooseDay(page, date);
    await openTicket(page);

    const dishes = ticket(page).getByRole('list', { name: 'Dishes on the ticket' }).getByRole('listitem');
    await expect(dishes).toHaveCount(2);
    await expect(dishes.filter({ hasText: soup.name })).toHaveCount(1);
    await expect(dishes.filter({ hasText: pasta.name })).toHaveCount(1);
    await expect(ticket(page)).toContainText(/45\.00\sRON/); // 2 × 12.50 + 20.00: the quantities came back too
    await expect(ticket(page).getByRole('button', { name: /^12:15/ })).toHaveAttribute('aria-pressed', 'true');
  });
});
