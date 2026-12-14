import { readFile } from 'node:fs/promises';
import { expect, Page, test } from '@playwright/test';
import { expectNoA11yViolations } from './support/a11y';
import { signInAsCounter, staff } from './support/api';
import { fillSignIn, registerNewStudent, signInThroughPage, signOut } from './support/auth';
import { goTo, goToStaffPage } from './support/nav';
import { totpCode } from './support/totp';

// The profile and the student's own data (D68, UC-36 to UC-39) through the real UI and API: a student changes the name,
// hides an allergen that the account keeps across a sign-out, downloads the data and chooses the emails' language; a
// student deletes the account after the API's refusals (a wrong password, money in the wallet); the administrator finds,
// deactivates and reactivates a student. Every student is new, so the tests stay re-runnable on one database. Desktop and phone.
test.describe('profile', () => {
  const me = (page: Page) => page.getByRole('main');

  test('name, allergens kept on the account, data download, the emails’ language → each saved and read back', async ({ page }) => {
    const student = await registerNewStudent(page);
    await goTo(page, 'Me');

    const name = me(page).getByLabel('Name', { exact: true });
    await expect(name).toHaveValue(student.name);
    await expect(me(page)).toContainText(student.email);
    await name.fill('E2E Renamed (SYNTHETIC)');
    await me(page).getByRole('button', { name: 'Save name' }).click();
    await expect(me(page).getByRole('status').filter({ hasText: 'Your name is saved.' })).toBeVisible();
    await expect(page.locator('cc-account-card')).toContainText('E2E Renamed (SYNTHETIC)');

    const milk = page.locator('[data-me-allergens] [data-allergen="Milk"] input');
    await milk.check();
    await expect.poll(async () => ((await (await page.request.get('/api/v1/me/profile')).json()) as { hiddenAllergens: string[] }).hiddenAllergens)
      .toEqual(['Milk']);

    // Signing out forgets the choice on this browser (D49); signing in again brings it back from the account (D68).
    await signOut(page, 'student');
    expect(await page.evaluate(() => localStorage.getItem('cc.avoidedAllergens'))).toBeNull();
    await fillSignIn(page, student);
    await expect(page).toHaveURL(/\/$/);
    await goTo(page, 'Me');
    await expect(page.locator('[data-me-allergens] [data-allergen="Milk"] input')).toBeChecked();
    await expect(me(page).getByLabel('Name', { exact: true })).toHaveValue('E2E Renamed (SYNTHETIC)');

    const download = page.waitForEvent('download');
    await me(page).getByRole('button', { name: 'Download my data' }).click();
    const file = await download;
    expect(file.suggestedFilename()).toMatch(/^campuscanteen-my-data-\d{4}-\d{2}-\d{2}\.json$/);
    const data = JSON.parse(await readFile(await file.path(), 'utf8')) as { account: Record<string, unknown> };
    expect(data.account).toMatchObject({ email: student.email, name: 'E2E Renamed (SYNTHETIC)', hiddenAllergens: ['Milk'] });
    expect(JSON.stringify(data)).not.toMatch(/passwordHash|securityStamp/i);

    await expect(page.locator('[data-email-language]')).toContainText('the language of the page you are on');
    await expectNoA11yViolations(page, 'Me as the profile');
    await page.getByRole('button', { name: 'Română' }).click();
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Profil');
    await expect(page.locator('[data-email-language]')).toHaveText('Emailurile îți vin în limba Română.');
    expect(((await (await page.request.get('/api/v1/me/profile')).json()) as { language: string }).language).toBe('ro');
  });

  test('delete my account → a wrong password and money left are refused, then the account goes and cannot sign in', async ({ page, request }) => {
    const student = await registerNewStudent(page);
    await signInAsCounter(request);
    expect((await request.post('/api/v1/wallets/top-ups', { data: { email: student.email, amount: 5 } })).status()).toBe(201);

    await goTo(page, 'Me');
    await me(page).getByRole('button', { name: 'Delete my account' }).click();
    const dialog = page.getByRole('dialog', { name: 'Delete my account' });
    await dialog.getByLabel('Current password', { exact: true }).fill('not-my-password');
    await dialog.getByRole('button', { name: 'Delete for good' }).click();
    await expect(dialog.getByText('Your current password is not right.')).toBeVisible();

    await dialog.getByLabel('Current password', { exact: true }).fill(student.password);
    await dialog.getByRole('button', { name: 'Delete for good' }).click();
    await expect(dialog.getByRole('alert')).toContainText('Your wallet still holds money.');
    await expectNoA11yViolations(page, 'the delete dialog with a refusal');

    expect((await request.post('/api/v1/wallets/payouts', { data: { email: student.email } })).status()).toBe(200);
    await dialog.getByRole('button', { name: 'Delete for good' }).click();
    await expect(page).toHaveURL(/\/sign-in\?reason=deleted$/);
    await expect(page.getByRole('status')).toContainText('Your account is deleted.');

    await fillSignIn(page, student);
    await expect(page.getByRole('alert')).toContainText('That email and password do not match an account.');
  });

  test('the administrator’s students → search, deactivate (the student is signed out), reactivate', async ({ page, browser }) => {
    const student = await registerNewStudent(page);

    const { viewport, isMobile, hasTouch, baseURL } = test.info().project.use;
    const adminContext = await browser.newContext({ viewport, isMobile, hasTouch, baseURL });
    const admin = await adminContext.newPage();
    await signInThroughPage(admin, 'admin', { ...staff.admin, code: totpCode(staff.admin.totpSecret) });
    await expect(admin).toHaveURL(/\/admin$/);
    await goToStaffPage(admin, 'Administrator', 'Students');
    await expect(admin.getByRole('heading', { level: 1 })).toHaveText('Students');

    await admin.getByLabel('Name or email').fill(student.email);
    await admin.getByRole('button', { name: 'Search', exact: true }).click();
    const row = admin.locator('table[data-students] tbody tr');
    await expect(row).toHaveCount(1);
    await expect(row).toContainText(student.email);
    await row.getByRole('button', { name: `Deactivate ${student.name}` }).click();
    await expect(admin.getByRole('status')).toContainText('is deactivated and signed out');
    await expect(row).toContainText('Deactivated');
    await expectNoA11yViolations(admin, 'the students page with a deactivated student');

    // The student's next request finds the session ended (R18), and the sign-in is refused.
    await goTo(page, 'Week');
    await expect(page).toHaveURL(/\/sign-in\?/);
    await fillSignIn(page, student);
    await expect(page.getByRole('alert')).toBeVisible();

    await row.getByRole('button', { name: `Reactivate ${student.name}` }).click();
    await expect(admin.getByRole('status')).toContainText('is active again and can sign in');
    await fillSignIn(page, student);
    await expect(page).toHaveURL(/\/week$/);

    await goToStaffPage(admin, 'Administrator', 'Profile');
    await expect(admin.getByRole('heading', { level: 1 })).toHaveText('Profile');
    await expect(admin.getByLabel('Name', { exact: true })).toHaveValue(staff.admin.name);
    await adminContext.close();
  });
});
