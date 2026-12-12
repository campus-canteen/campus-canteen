import { APIRequestContext, expect, test } from '@playwright/test';
import { expectNoA11yViolations } from '../e2e/support/a11y';
import { createDish, publishMenu, runId, settings, signInAsManager, staff } from '../e2e/support/api';
import { registerNewStudent, signInThroughPage, signOut } from '../e2e/support/auth';
import { fakeCamera, ticketSvg } from '../e2e/support/camera';
import { exportOf, saveCsv } from '../e2e/support/download';
import { goTo, goToStaffPage } from '../e2e/support/nav';
import { DailyMenu } from '../src/app/core/models/api.models';
import { formatMenuDate } from '../src/app/core/time/canteen-time';

/** The flow needs a few minutes of today still open: closer to the 23:59 cutoff it could not finish. */
const LATEST_START = '23:45:00';

/**
 * Today's menu with these dishes: published with them on a fresh database, or, on a database that already has today's
 * menu, that menu updated (route 10) with the dishes added and one more place in every window.
 */
async function todaysMenuWith(request: APIRequestContext, today: string, dishIds: string[]): Promise<void> {
  const existing = await request.get(`/api/v1/daily-menus/by-date/${today}`);
  if (existing.status() !== 200) {
    await publishMenu(request, today, dishIds, { portions: 5, capacity: 5 });
    return;
  }
  const menu = (await existing.json()) as DailyMenu;
  const response = await request.put(`/api/v1/daily-menus/${menu.id}`, {
    data: {
      entries: [
        ...menu.entries.map(entry => ({ menuItemId: entry.menuItemId, portionsTotal: entry.portionsTotal })),
        ...dishIds.map(menuItemId => ({ menuItemId, portionsTotal: 5 }))
      ],
      slots: menu.slots.map(slot => ({ start: slot.start, end: slot.end, capacity: slot.capacity + 1 }))
    }
  });
  expect(response.status(), `add the dishes to the menu of ${today}`).toBe(200);
}

// Sprint 8 item 5 (ADR 065's gap): the whole day of one order through the real UI and API, on the late run's API, whose
// cutoff is 23:59 (playwright.late.config.ts), so today is still open. The manager publishes today's menu, a student
// orders both dishes for today, the counter scans the ticket with the camera (the row found, its Mark picked up
// focused) and hands it out, the student rates one dish up and one down (R31, D65), and the manager's period report
// shows each dish's Liked and its CSV the counts.
test.describe('rate a dish', () => {
  test('today\'s order is scanned and picked up → the student rates its dishes → the period report shows Liked', async ({ page, request }) => {
    await signInAsManager(request);
    const canteen = await settings(request);
    expect(canteen.todayOrdersClosed, 'the late run needs an API with a 23:59 cutoff: npm run e2e:late starts one').toBe(false);
    test.skip(canteen.nowLocal > LATEST_START, `Too close to the cutoff (${canteen.nowLocal}) for the flow to finish today.`);
    const today = canteen.today;
    const soup = await createDish(request, `Rated soup ${runId}`, 'Soup', 9.5);
    const main = await createDish(request, `Rated main ${runId}`, 'Main', 18);
    await todaysMenuWith(request, today, [soup.id, main.id]);

    // The student orders both dishes for today and keeps the ticket's QR code.
    const student = await registerNewStudent(page);
    await page.getByRole('button', { name: formatMenuDate(today) }).click();
    for (const dish of [soup, main]) {
      await page.locator('cc-product-card', { hasText: dish.name }).getByRole('button', { name: 'Add to cart' }).click();
    }
    await page.getByRole('button', { name: /Place pre-order/ }).click();
    await expect(page.getByText('Lunch is on its way.')).toBeVisible();
    const qr = page.getByRole('img', { name: /^QR code of order #[0-9A-F]{6}$/ });
    await expect(qr).toBeVisible();
    const svg = await ticketSvg(qr);
    await signOut(page, 'student');

    // The counter scans it: the row is found and its Mark picked up has the focus; pressing it hands the order out.
    await page.context().addInitScript(fakeCamera, svg);
    await signInThroughPage(page, 'staff', staff.counter);
    await expect(page).toHaveURL(/\/counter$/);
    await page.getByRole('button', { name: 'Scan ticket' }).click();
    await expect(page.getByText(`${student.name}: order found. Press Mark picked up.`)).toBeVisible();
    await expect(page.getByRole('dialog', { name: 'Scan a ticket' })).toBeHidden();
    const row = page.locator('tr[data-found]');
    await expect(row).toContainText(student.name);
    const pickUp = row.getByRole('button', { name: 'Mark picked up' });
    await expect(pickUp).toBeFocused();
    await pickUp.click();
    await expect(row).toContainText('Picked up');
    await signOut(page, 'staff');

    // The student rates the picked-up order: thumbs up for the soup, thumbs down for the main.
    await signInThroughPage(page, 'student', student);
    await expect(page).toHaveURL(/\/$/);
    await goTo(page, 'My orders');
    await page.getByRole('link', { name: new RegExp(formatMenuDate(today)) }).click();
    await expect(page.getByRole('heading', { name: 'How was it?' })).toBeVisible();
    const soupThumbs = page.getByRole('group', { name: `Rate ${soup.name}` });
    const mainThumbs = page.getByRole('group', { name: `Rate ${main.name}` });
    const said = page.locator('[data-rate-message]');
    await soupThumbs.getByRole('button', { name: 'Thumbs up' }).click();
    await expect(said).toHaveText(`Saved: thumbs up for ${soup.name}.`);
    await mainThumbs.getByRole('button', { name: 'Thumbs down' }).click();
    await expect(said).toHaveText(`Saved: thumbs down for ${main.name}.`);
    await expect(soupThumbs.getByRole('button', { name: 'Thumbs up' })).toHaveAttribute('aria-pressed', 'true');
    await expect(soupThumbs.getByRole('button', { name: 'Thumbs down' })).toHaveAttribute('aria-pressed', 'false');
    await expect(mainThumbs.getByRole('button', { name: 'Thumbs up' })).toHaveAttribute('aria-pressed', 'false');
    await expect(mainThumbs.getByRole('button', { name: 'Thumbs down' })).toHaveAttribute('aria-pressed', 'true');
    await expectNoA11yViolations(page, 'the order page with its dishes rated');
    await signOut(page, 'student');

    // The manager's period report (the last days up to today by default): Liked, and the CSV's counts.
    await signInThroughPage(page, 'staff', staff.manager);
    await goToStaffPage(page, 'Manager', 'Reports');
    await page.getByRole('button', { name: 'Period', exact: true }).click();
    const dishes = page.locator('table[data-period-dishes]');
    await expect(dishes.getByRole('row').filter({ hasText: soup.name }).locator('[data-liked]')).toHaveText(/^\s*100\s%\sof\s1\srating\s*$/);
    await expect(dishes.getByRole('row').filter({ hasText: main.name }).locator('[data-liked]')).toHaveText(/^\s*0\s%\sof\s1\srating\s*$/);
    const csv = await saveCsv(page, exportOf(page, 'Portions per dish over the period'));
    expect(csv.lines[0]).toMatch(/,Thumbs up,Ratings$/);
    expect(csv.lines.find(line => line.startsWith(`${soup.name},`))).toMatch(/,1,1$/);
    expect(csv.lines.find(line => line.startsWith(`${main.name},`))).toMatch(/,0,1$/);
  });
});
