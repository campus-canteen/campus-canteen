import { expect, Page, test } from '@playwright/test';
import { createDish, freeMenuDates, publishMenu, runId, signInAsManager, staff } from './support/api';
import { registerNewStudent, signInThroughPage } from './support/auth';
import { goTo, goToStaffPage, isPhone } from './support/nav';
import { formatMenuDate } from '../src/app/core/time/canteen-time';

// The page map (README §8.5): every place reachable by link and by URL, back and forward, the current place marked, and
// the cart kept while moving around. Everyone signs in through the pages (B3). Runs on a desktop and on a phone
// (playwright.config.ts).
test.describe('navigation', () => {
  const current = (page: Page, nav: string) => page.getByRole('navigation', { name: nav }).locator('[aria-current="page"]');
  const heading = (page: Page) => page.getByRole('heading', { level: 1 });

  test('student places by link, back and forward, the cart kept across pages', async ({ page, request }) => {
    await signInAsManager(request);
    const [date] = await freeMenuDates(request, 1);
    const soup = await createDish(request, `Navigation soup ${runId}`);
    await publishMenu(request, date, [soup.id], { portions: 5, capacity: 5 });

    await registerNewStudent(page);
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

  test('every student place opens by URL, and an unknown URL goes to the menu', async ({ page }) => {
    await registerNewStudent(page);
    const places: [string, string][] = [['/week', 'This week'], ['/ticket', 'Your ticket'], ['/orders', 'My orders'], ['/me', 'Me']];
    for (const [url, title] of places) {
      await page.goto(url);
      await expect(heading(page), url).toHaveText(title);
    }

    await page.goto('/nowhere');
    await expect(page).toHaveURL(/\/$/);
  });

  // WCAG 2.4.1: with <base href="/">, a bare href="#content" left every page but the menu (Sprint 7 item 5).
  test('the skip link on a page other than the menu → the focus is in the page, which stays', async ({ page }) => {
    await registerNewStudent(page);
    await page.goto('/week');
    await expect(heading(page)).toHaveText('This week');

    await page.keyboard.press('Tab');
    await expect(page.getByRole('link', { name: 'Skip to content' })).toBeFocused();
    await page.keyboard.press('Enter');

    await expect(page.locator('#content')).toBeFocused();
    await expect(page).toHaveURL(/\/week$/);
    await expect(heading(page)).toHaveText('This week');
  });

  test('every manager place opens by URL; the rail, back and forward', async ({ page }) => {
    await signInThroughPage(page, 'staff', staff.manager);
    await expect(page).toHaveURL(/\/manage$/);
    const places: [string, string][] = [
      ['/manage', 'Today'], ['/manage/menus', 'Menus'], ['/manage/dishes', 'Dishes'], ['/manage/forecast', 'Forecast'], ['/manage/reports', 'Reports']
    ];
    for (const [url, title] of places) {
      await page.goto(url);
      await expect(heading(page), url).toHaveText(title);
    }

    await goToStaffPage(page, 'Manager', 'Reports');
    await expect(page).toHaveURL(/\/manage\/reports$/);
    if (!isPhone(page)) await expect(current(page, 'Manager')).toHaveText('Reports');
    await goToStaffPage(page, 'Manager', 'Menus');
    await expect(heading(page)).toHaveText('Menus');
    await page.goBack();
    await expect(heading(page)).toHaveText('Reports');
  });

  test('the student top bar in French, the longest texts → nothing runs past the page at any width', async ({ page }) => {
    test.skip(isPhone(page), 'a phone has the bottom bar');
    await registerNewStudent(page);
    await page.evaluate(() => localStorage.setItem('cc.language', 'fr'));
    await page.reload();
    await expect(page.locator('header')).toContainText('Fermé aujourd’hui');
    for (const width of [768, 1024, 1280, 1600]) {
      await page.setViewportSize({ width, height: 800 });
      await expect(page.locator('header').getByRole('link', { name: 'Dépenses' })).toBeVisible({ visible: width >= 1024 });
      expect(await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth), `at ${width} px`).toBeLessThanOrEqual(0);
    }
  });

  test('the wide rail hides to its strip of icons, keeps the choice over a reload and shows again', async ({ page }) => {
    test.skip(isPhone(page), 'the rail folds from 1024 px; a phone has the drawer');
    await signInThroughPage(page, 'staff', staff.manager);
    const rail = page.locator('#staff-rail');

    await rail.getByRole('button', { name: 'Hide menu' }).click();
    await expect(rail.getByRole('button', { name: 'Show menu' })).toBeFocused();
    await expect(rail.getByRole('button', { name: 'Sign out' })).toBeHidden();
    await expect.poll(async () => (await rail.boundingBox())?.width).toBeLessThan(60);

    await rail.getByRole('link', { name: 'Forecast', exact: true }).click();
    await expect(heading(page)).toHaveText('Forecast');
    await expect(current(page, 'Manager')).toHaveAccessibleName('Forecast');

    await page.reload();
    await expect(heading(page)).toHaveText('Forecast');
    await expect(rail.getByRole('button', { name: 'Show menu' })).toBeVisible();

    await rail.getByRole('button', { name: 'Show menu' }).click();
    await expect(rail.getByRole('button', { name: 'Sign out' })).toBeVisible();
    await expect(rail.getByRole('button', { name: 'Hide menu' })).toBeFocused();
    await expect.poll(async () => (await rail.boundingBox())?.width).toBeGreaterThan(200);
  });
});
