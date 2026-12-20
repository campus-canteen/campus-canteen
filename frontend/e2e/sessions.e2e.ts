import { expect, test } from '@playwright/test';
import { expectNoA11yViolations } from './support/a11y';
import { registerNewStudent, signInThroughPage } from './support/auth';
import { goTo } from './support/nav';

// Where the account is signed in (R44, D78, UC-44): a new student signs in on a second browser, sees both in Me, signs
// the other one out (it is sent to the sign-in page at its next page), then signs out everywhere and lands on the
// sign-in page that says so. Each browser is its own context. Publishes nothing. Desktop and phone.
test.describe('sessions', () => {
  test('sign in twice, sign the other device out, then sign out everywhere → each device is signed out', async ({ page, browser }) => {
    const student = await registerNewStudent(page);
    const { viewport, isMobile, hasTouch, baseURL } = test.info().project.use;
    const otherContext = await browser.newContext({ viewport, isMobile, hasTouch, baseURL });
    const other = await otherContext.newPage();
    await signInThroughPage(other, 'student', student);
    await expect(other).toHaveURL(/\/$/);

    await goTo(page, 'Me');
    const rows = page.locator('table[data-sessions] tbody tr');
    await expect(rows).toHaveCount(2);
    await expect(rows.first().locator('[data-current]')).toHaveText('This device');
    await expect(rows.nth(1).getByRole('button', { name: /^Sign out / })).toBeVisible();
    await expectNoA11yViolations(page, 'Me with two sessions');

    await rows.nth(1).getByRole('button', { name: /^Sign out / }).click();
    await expect(rows).toHaveCount(1);
    await expect(page.getByRole('button', { name: 'Sign out everywhere' })).toBeFocused();

    await other.goto('/me');
    await expect(other).toHaveURL(/\/sign-in/);
    await otherContext.close();

    await page.getByRole('button', { name: 'Sign out everywhere' }).click();
    await expect(page).toHaveURL(/\/sign-in\?reason=everywhere$/);
    await expect(page.getByRole('status')).toHaveText('You are signed out on every device. Sign in again to continue here.');
    await expectNoA11yViolations(page, 'the sign-in page after Sign out everywhere');

    await page.goto('/me');
    await expect(page).toHaveURL(/\/sign-in/);
  });
});
