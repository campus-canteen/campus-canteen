import { expect, Page, test } from '@playwright/test';
import { createDish, deleteMenu, freeMenuDates, publishMenu, runId, settings, signInAsManager, staff, todaysMenu } from './support/api';
import { expectNoA11yViolations } from './support/a11y';
import { registerNewStudent, signInThroughPage } from './support/auth';
import { openTicket } from './support/nav';
import { totpCode } from './support/totp';
import { formatMenuDate } from '../src/app/core/time/canteen-time';

// The automated accessibility check of every page (Sprint 7 item 5, WCAG 2.2 AA; DESIGN.md, Accessibility): each test
// signs in and arranges its data in English, the way the other flows do, then opens every route of its area by URL in
// English, Romanian and French and once more in English on the dark theme, and scans each with axe (support/a11y.ts).
// A phone runs English only: the layout is what differs there, the words are the desktop's. The states a page opens
// (dialogs, errors, editors, confirms) are scanned inside the flows that already reach them.
// The counter's list with orders is not here: today is closed in these tests, so no order for today exists (its rows
// are checked by the page's specs and by hand). The student's test cancels its order and gives its menu day back.
interface Route { url: string; ready: string }
interface Pass { language: 'en' | 'ro' | 'fr'; dark: boolean }

const ENGLISH: Pass = { language: 'en', dark: false };
/** English is last again, so what follows a scan (a cancel, a sign-out) finds the words the helpers type. */
const EVERY_PASS: Pass[] = [ENGLISH, { language: 'ro', dark: false }, { language: 'fr', dark: false }, { language: 'en', dark: true }];

/** The language the app starts in is `localStorage['cc.language']` (LanguageStore), read before it boots. */
const startIn = (page: Page, language: Pass['language']) => page.evaluate(chosen => localStorage.setItem('cc.language', chosen), language);

/**
 * Scans every route in each pass of this project. A route is ready when `ready` shows (a selector, never a word: the
 * words change with the language) and its requests have been answered, so the scan reads the page, not its loading.
 */
async function scanRoutes(page: Page, routes: Route[]): Promise<void> {
  const passes = test.info().project.name === 'desktop' ? EVERY_PASS : [ENGLISH];
  for (const pass of passes) {
    await page.emulateMedia({ colorScheme: pass.dark ? 'dark' : 'light' });
    await startIn(page, pass.language);
    for (const route of routes) {
      await page.goto(route.url);
      await expect(page.locator('html')).toHaveAttribute('lang', pass.language);
      await expect(page.locator(route.ready).first()).toBeVisible();
      await page.waitForLoadState('networkidle');
      await expectNoA11yViolations(page, `${route.url} in ${pass.language}${pass.dark ? ', dark' : ''}`);
    }
  }
  await page.emulateMedia({ colorScheme: 'light' });
}

test.describe('accessibility', () => {
  test.beforeEach(() => test.setTimeout(240_000));

  let published = '';
  test.afterEach(async ({ request }) => {
    if (!published) return;
    await signInAsManager(request);
    await deleteMenu(request, published);
    published = '';
  });

  test('signed out → every sign-in, register and forgot-password page passes in each language', async ({ page }) => {
    await page.goto('/sign-in');

    await scanRoutes(page, ['/sign-in', '/staff/sign-in', '/admin/sign-in', '/register', '/forgot-password']
      .map(url => ({ url, ready: '#content h1' })));
  });

  test('student with an order and a filled ticket → every page of the area passes in each language', async ({ page, request }) => {
    await signInAsManager(request);
    const [date] = await freeMenuDates(request, 1);
    const soup = await createDish(request, `Accessible soup ${runId}`, 'Soup', 12.5, { description: 'With basil (SYNTHETIC)', allergens: ['Celery', 'Milk'] });
    const pasta = await createDish(request, `Accessible pasta ${runId}`, 'Main', 20);
    await publishMenu(request, date, [soup.id, pasta.id], { portions: 10, capacity: 5 });
    published = date;
    const card = (name: string) => page.locator('cc-product-card', { hasText: name });

    await registerNewStudent(page);
    await page.getByRole('button', { name: formatMenuDate(date) }).click();
    await card(soup.name).getByRole('button', { name: 'Add to cart' }).click();
    await openTicket(page);
    await page.getByRole('button', { name: /Place pre-order/ }).click();
    await expect(page).toHaveURL(/\/orders\/[0-9a-f-]{36}\?placed=1$/);
    const order = new URL(page.url()).pathname;
    // A dish back on the ticket, so the ticket is scanned with a line and its windows; its save is answered before the
    // first page load, which would cancel it (frontend-testing rule 14).
    await page.getByRole('link', { name: 'Back to menu' }).click();
    await page.getByRole('button', { name: formatMenuDate(date) }).click();
    const saved = page.waitForResponse(response => response.url().endsWith('/api/v1/cart') && response.request().method() === 'PUT');
    await card(pasta.name).getByRole('button', { name: 'Add to cart' }).click();
    await saved;

    await scanRoutes(page, [
      { url: `/?day=${date}`, ready: 'cc-product-card' },
      { url: '/week', ready: '#content table tbody tr' },
      { url: '/ticket', ready: 'cc-cart-panel button[aria-pressed]' },
      { url: '/orders', ready: 'table[data-orders] tbody tr' },
      { url: order, ready: 'cc-qr-code' },
      { url: '/wallet', ready: '[data-balance]' },
      { url: '/notifications', ready: '[data-none], table[data-notifications]' },
      // What only the API's answer renders: the empty box here (this order is paid at the counter and not picked up, and
      // its day is after the period the page opens on), or the months if that ever changes.
      { url: '/spending', ready: '[data-empty-spending], [data-spending-months]' },
      { url: '/me', ready: 'cc-language-switch' }
    ]);

    await page.goto('/orders');
    const row = page.getByRole('row').filter({ hasText: formatMenuDate(date) });
    await row.getByRole('button', { name: 'Cancel order' }).click();
    await expect(row).toContainText('Cancelled');
  });

  test('manager with a menu today → every page of the area passes in each language', async ({ page, request }) => {
    await signInAsManager(request);
    const soup = await createDish(request, `Accessible today soup ${runId}`);
    await todaysMenu(request, (await settings(request)).today, soup.id);

    await signInThroughPage(page, 'staff', staff.manager);
    await expect(page).toHaveURL(/\/manage$/);

    await scanRoutes(page, [
      { url: '/manage', ready: '[data-updated]' },
      { url: '/manage/menus', ready: 'tbody[data-menu-date]' },
      { url: '/manage/dishes', ready: 'table[data-dishes] tbody tr' },
      { url: '/manage/forecast', ready: '#content h1' },
      { url: '/manage/reports', ready: '#content h1' },
      { url: '/manage/profile', ready: 'input[name="name"]' }
    ]);
  });

  test('counter staff on a day with a menu → the counter passes in each language', async ({ page, request }) => {
    await signInAsManager(request);
    const soup = await createDish(request, `Accessible counter soup ${runId}`);
    await todaysMenu(request, (await settings(request)).today, soup.id);

    await signInThroughPage(page, 'staff', staff.counter);
    await expect(page).toHaveURL(/\/counter$/);

    await scanRoutes(page, [{ url: '/counter', ready: '[data-updated]' }, { url: '/counter/profile', ready: 'input[name="name"]' }]);
  });

  test('administrator → the staff accounts, students, audit log and profile pages pass in each language', async ({ page }) => {
    await signInThroughPage(page, 'admin', { ...staff.admin, code: totpCode(staff.admin.totpSecret) });
    await expect(page).toHaveURL(/\/admin$/);

    await scanRoutes(page, [
      { url: '/admin', ready: 'table[data-staff] tbody tr' },
      { url: '/admin/students', ready: '[data-student-count]' },
      { url: '/admin/audit', ready: '[data-audit-count]' },
      { url: '/admin/profile', ready: 'input[name="name"]' }
    ]);
  });
});
