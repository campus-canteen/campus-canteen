import { APIRequestContext, expect, request as playwrightRequest, test } from '@playwright/test';
import { createDish, deleteMenu, freeMenuDates, publishMenu, runId, signInAsManager } from './support/api';
import { latestCode, newStudent, registerNewStudent } from './support/auth';
import { expectNoA11yViolations } from './support/a11y';

// D70: a student waits for a sold-out dish (R41), another student's cancel brings it back, and the bell and the
// notifications page say so (R39). The student under test uses the pages; the one who takes the last portion and gives it
// back is arranged through the API, in a request context of its own (its own cookie).

/** A new student signed up and signed in through the API (D53's three calls, then route 21). */
async function apiStudent(api: APIRequestContext): Promise<void> {
  const student = newStudent();
  expect((await api.post('/api/v1/accounts/register/code', { data: student })).status(), 'ask for the sign-up code').toBe(202);
  const code = await latestCode(api, student.email);
  expect((await api.post('/api/v1/accounts/register/verify', { data: { email: student.email, code } })).status(), 'verify the code').toBe(201);
  expect((await api.post('/api/v1/auth/sign-in', { data: { email: student.email, password: student.password } })).status(), 'sign in').toBe(200);
}

test.describe('notifications', () => {
  let menuDate = '';

  test.afterEach(async ({ request }) => {
    if (!menuDate) return;
    await signInAsManager(request);
    await deleteMenu(request, menuDate);
    menuDate = '';
  });

  test('wait for a sold-out dish, another student cancels → the bell counts it, the page says it is back, mark all read', async ({ page, request }) => {
    await signInAsManager(request);
    const [date] = await freeMenuDates(request, 1);
    const soup = await createDish(request, `Waitlist soup ${runId}`);
    await publishMenu(request, date, [soup.id], { portions: 1, capacity: 5 });
    menuDate = date;

    const first = await playwrightRequest.newContext({ baseURL: test.info().project.use.baseURL });
    await apiStudent(first);
    const placed = await first.post('/api/v1/orders', { data: { menuDate: date, pickupStart: '12:00:00', lines: [{ menuItemId: soup.id, quantity: 1 }] } });
    expect(placed.status(), 'the first student takes the last portion').toBe(201);
    const order = (await placed.json()) as { id: string };

    await registerNewStudent(page);
    await page.goto(`/?day=${date}`);
    const card = page.locator('cc-product-card', { hasText: soup.name });
    await expect(card.getByRole('button', { name: 'Sold out' })).toBeDisabled();
    const wait = card.getByRole('button', { name: 'Tell me when it’s back' });
    await wait.click();
    await expect(wait).toHaveAttribute('aria-pressed', 'true');
    await expect(card.getByText('You are on the list.')).toBeVisible();
    await expectNoA11yViolations(page, 'a sold-out dish waited for');

    expect((await first.post(`/api/v1/orders/${order.id}/cancel`)).status(), 'the first student cancels').toBe(204);
    await first.dispose();

    await page.locator('a[data-bell]').click();
    await expect(page).toHaveURL(/\/notifications$/);
    await expect(page.locator('a[data-bell] [data-unread]')).toHaveText('1');
    const row = page.locator('tr[data-notification="DishBack"]');
    await expect(row).toContainText(`${soup.name} is back for`);
    await expect(row).toContainText('New');
    await expectNoA11yViolations(page, 'the notifications page with one unread');

    await page.getByRole('button', { name: 'Mark all as read' }).click();
    await expect(page.getByText('All marked as read.')).toBeVisible();
    await expect(row).toContainText('Read');
    await expect(page.locator('a[data-bell] [data-unread]')).toHaveCount(0);

    await row.getByRole('link', { name: 'See the menu' }).click();
    await expect(card.getByRole('button', { name: 'Add to cart' })).toBeEnabled();
  });
});
