import { readFileSync } from 'node:fs';
import { expect, Page, test } from '@playwright/test';
import { createDish, deleteMenu, freeMenuDates, publishMenu, runId, signInAsManager } from './support/api';
import { latestCode, newStudent } from './support/auth';

// The UI in three languages (D57) through the real UI and API: the switch on the sign-in page reloads the app in
// Romanian (`<html lang="ro">`, the page's words translated), a student signs up in Romanian and the code arrives in a
// Romanian email the mail folder still reads (L6), the cart survives a switch to French in Me (the switch saves it to
// the API before the reload, D60), and English comes back. The words are read from the translation files by their ids,
// so a reworded translation does not break the test; the two headings are written out to show the files really load.
// The test gives its menu day back, so two runs on one database stay within the free days (frontend-testing skill).
type Translations = Record<string, string>;
const words = (language: 'ro' | 'fr'): Translations =>
  (JSON.parse(readFileSync(`src/locale/messages.${language}.json`, 'utf-8')) as { translations: Translations }).translations;
const ro = words('ro');
const fr = words('fr');

/** A menu day as the app labels it in a language (`formatMenuDate`'s options). */
const dayIn = (locale: string, date: string) => {
  const [year, month, day] = date.split('-').map(Number);
  return new Date(Date.UTC(year, month - 1, day)).toLocaleDateString(locale, { timeZone: 'UTC', weekday: 'short', day: 'numeric', month: 'short' });
};

const switchTo = (page: Page, name: 'Română' | 'Français' | 'English') => page.getByRole('button', { name, exact: true }).click();
const profile = (page: Page) => page.getByRole('navigation').filter({ visible: true }).getByRole('link', { name: /^Profil\b/ });

test.describe('languages', () => {
  let published = '';
  test.afterEach(async ({ request }) => {
    if (!published) return;
    await signInAsManager(request);
    await deleteMenu(request, published);
    published = '';
  });

  test('Romanian from the sign-in page, a Romanian sign-up email, the cart kept across French, then English', async ({ page, request }) => {
    await signInAsManager(request);
    const [date] = await freeMenuDates(request, 1);
    const soup = await createDish(request, `Language soup ${runId}`, 'Soup', 9.5);
    await publishMenu(request, date, [soup.id], { portions: 1, capacity: 5 });
    published = date;

    await page.goto('/sign-in');
    await expect(page.locator('html')).toHaveAttribute('lang', 'en');
    await switchTo(page, 'Română');
    await expect(page.locator('html')).toHaveAttribute('lang', 'ro');
    await expect(page.getByRole('button', { name: ro['signIn.submit'], exact: true })).toBeVisible();

    await page.getByRole('link', { name: ro['register.heading'], exact: true }).click();
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Creează un cont');
    const student = newStudent();
    await page.getByLabel(ro['field.name'], { exact: true }).fill(student.name);
    await page.getByLabel(ro['field.email'], { exact: true }).fill(student.email);
    await page.getByLabel(ro['field.password'], { exact: true }).fill(student.password);
    await page.getByLabel(ro['field.confirmPassword'], { exact: true }).fill(student.password);
    await page.getByRole('button', { name: ro['register.sendCode'] }).click();
    await expect(page.getByRole('heading', { level: 1 })).toHaveText(ro['register.checkEmail']);
    // The email was asked for in Romanian; its subject still carries the code the mail folder reads (L6).
    await page.getByLabel(ro['field.code'], { exact: true }).fill(await latestCode(request, student.email));
    await page.getByRole('button', { name: ro['register.create'] }).click();
    await expect(page).toHaveURL(/\/$/);

    await page.getByRole('button', { name: dayIn('ro', date) }).click();
    const card = page.locator('cc-product-card', { hasText: soup.name });
    await card.getByRole('button', { name: ro['dish.addToCart'] }).click();
    await expect(card.locator('[data-add]')).toHaveText(ro['dish.allInCart']);

    await profile(page).click();
    await switchTo(page, 'Français');
    await expect(page.locator('html')).toHaveAttribute('lang', 'fr');
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Profil');
    await page.getByRole('navigation').filter({ visible: true }).getByRole('link', { name: /^Menu\b/ }).click();
    await page.getByRole('button', { name: dayIn('fr', date) }).click();
    // The portion is still in the cart after the reload: the card says so in French.
    await expect(card.locator('[data-add]')).toHaveText(fr['dish.allInCart']);
    await expect(card.locator('[data-add]')).toBeDisabled();

    await profile(page).click();
    await switchTo(page, 'English');
    await expect(page.locator('html')).toHaveAttribute('lang', 'en');
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Me');
  });
});
