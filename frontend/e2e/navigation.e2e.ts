import { expect, Page, test } from '@playwright/test';
import { createDish, freeMenuDates, publishMenu, runId, signInAsManager, signInAsNewStudent } from './support/api';
import { goTo, goToStaffPage, isPhone, switchArea } from './support/nav';
import { formatMenuDate } from '../src/app/core/time/canteen-time';

// The page map (README §8.5, Sprint 5 step A2): every place reachable by link and by URL, back and forward, the current
// place marked, and the cart kept while moving around. Runs on a desktop and on a phone (playwright.config.ts).
test.describe('navigation', () => {
  const current = (page: Page, nav: string) => page.getByRole('navigation', { name: nav }).locator('[aria-current="page"]');
  const heading = (page: Page) => page.getByRole('heading', { level: 1 });

  test('student places by link, back and forward, the cart kept across pages', async ({ page, request }) => {
    await signInAsManager(request);
    await signInAsNewStudent(page.request);
    const [date] = await freeMenuDates(request, 1);
    const soup = await createDish(request, `Navigation soup ${runId}`);
    await publishMenu(request, date, [soup.id], { portions: 5, capacity: 5 });

    await page.goto('/');
    await expect(current(page, 'Student')).toHaveText('Menu');
    await expect(page).toHaveTitle('Menu | CampusCanteen');
    await page.getByRole('button', { name: formatMenuDate(date) }).click();
    await page.locator('cc-product-card', { hasText: soup.name }).getByRole('button', { name: 'Add to cart' }).click();

    await goTo(page, 'Ticket');
    await expect(page).toHaveURL(/\/ticket$/);
    await expect(current(page, 'Student')).toContainText('Ticket');
    await expect(current(page, 'Student')).toContainText('1');
    await expect(page.getByRole('main')).toContainText(soup.name);
    await expect(page.getByRole('main')).toContainText(`Lunch on ${formatMenuDate(date)}`);

    await goTo(page, 'Week');
    await expect(page).toHaveURL(/\/week$/);
    await expect(heading(page)).toHaveText('This week');
    await goTo(page, 'Me');
    await expect(heading(page)).toHaveText('Me');

    await page.goBack();
    await expect(page).toHaveURL(/\/week$/);
    await page.goBack();
    await expect(page).toHaveURL(/\/ticket$/);
    await page.goForward();
    await expect(page).toHaveURL(/\/week$/);

    await goTo(page, 'Menu');
    await expect(heading(page)).toHaveText(`Menu for ${formatMenuDate(date)}`);
    await expect(page.locator('cc-cart-panel')).toContainText(soup.name);

    await goTo(page, 'My orders');
    await expect(page).toHaveURL(/\/orders$/);
    await expect(heading(page)).toHaveText('My orders');
  });

  test('every place opens by URL, and an unknown URL goes to the menu', async ({ page }) => {
    await signInAsNewStudent(page.request);
    const places: [string, string][] = [
      ['/week', 'This week'], ['/ticket', 'Your ticket'], ['/orders', 'My orders'], ['/me', 'Me'],
      ['/manage', 'Today'], ['/manage/menus', 'Plan a day'], ['/manage/dishes', 'Dishes'], ['/manage/forecast', 'Forecast'],
      ['/manage/reports', 'Reports'], ['/counter', 'Counter'], ['/admin', 'Administration'],
      ['/sign-in', 'Sign in'], ['/register', 'Create an account']
    ];
    for (const [url, title] of places) {
      await page.goto(url);
      await expect(heading(page), url).toHaveText(title);
    }

    await page.goto('/nowhere');
    await expect(page).toHaveURL(/\/$/);
  });

  test('the areas: the switch, the manager rail, back to the student', async ({ page }) => {
    await signInAsManager(page.request);

    await page.goto('/me');
    await switchArea(page, 'Manager');
    await expect(page).toHaveURL(/\/manage$/);
    await expect(heading(page)).toHaveText('Today');

    await goToStaffPage(page, 'Manager', 'Reports');
    await expect(page).toHaveURL(/\/manage\/reports$/);
    if (!isPhone(page)) await expect(current(page, 'Manager')).toHaveText('Reports');
    await page.getByRole('main').getByRole('link', { name: 'Go to Menus' }).click();
    await expect(heading(page)).toHaveText('Plan a day');
    await page.goBack();
    await expect(heading(page)).toHaveText('Reports');

    await switchArea(page, 'Counter staff');
    await expect(page).toHaveURL(/\/counter$/);
    await switchArea(page, 'Student');
    await expect(page).toHaveURL(/\/$/);
  });
});
