import { expect, Page, test } from '@playwright/test';
import { createDish, deleteMenu, freeMenuDates, publishMenu, runId, signInAsManager } from './support/api';
import { registerNewStudent } from './support/auth';
import { goTo } from './support/nav';
import { expectNoA11yViolations } from './support/a11y';

// Favourite dishes (R43): a student stars a dish on the menu, finds it in Me, sees it first in its group on the next
// visit to the menu, and removes it in Me. The test gives its menu day back, so two runs on one database stay within
// the free days (frontend-testing skill). Desktop and phone.
test.describe('favourites', () => {
  let published = '';
  test.afterEach(async ({ request }) => {
    if (!published) return;
    await signInAsManager(request);
    await deleteMenu(request, published);
    published = '';
  });

  const names = (page: Page) => page.getByRole('region', { name: 'Soup' }).locator('cc-product-card h3');
  const star = (page: Page, name: string) => page.locator('cc-product-card', { hasText: name }).getByRole('button', { name: 'Favourite' });

  test('star a dish → it is in Me and first in its group on the menu; remove it in Me → gone', async ({ page, request }) => {
    await signInAsManager(request);
    const [date] = await freeMenuDates(request, 1);
    // Both soups: by name, "A … soup" comes first until the other is starred.
    const first = await createDish(request, `A fav soup ${runId}`);
    const second = await createDish(request, `B fav soup ${runId}`);
    await publishMenu(request, date, [first.id, second.id], { portions: 10, capacity: 5 });
    published = date;

    await registerNewStudent(page);
    await page.goto(`/?day=${date}`);
    await expect(names(page)).toHaveText([first.name, second.name]);
    await star(page, second.name).click();
    await expect(star(page, second.name)).toHaveAttribute('aria-pressed', 'true');
    await expect(star(page, second.name)).toBeFocused();
    await expectNoA11yViolations(page, 'the menu with a starred dish');

    await goTo(page, 'Me');
    const favourites = page.locator('table[data-favourites]');
    await expect(favourites.locator('tbody tr')).toHaveCount(1);
    await expect(favourites).toContainText(second.name);
    await expectNoA11yViolations(page, 'Me with a favourite dish');

    await page.goto(`/?day=${date}`);
    await expect(names(page)).toHaveText([second.name, first.name]);

    await goTo(page, 'Me');
    await page.getByRole('button', { name: `Remove ${second.name} from favourites` }).click();
    await expect(page.locator('[data-favourites-empty]')).toBeFocused();
    await expect(page.locator('[data-favourites-empty]')).toContainText('No favourite dishes yet.');
  });
});
