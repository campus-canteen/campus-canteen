import { expect, Page, test } from '@playwright/test';
import { runId, staff } from './support/api';
import { fillSignIn, latestCode, registerNewStudent, signInThroughPage, signOut } from './support/auth';
import { goTo, isPhone } from './support/nav';
import { totpCode } from './support/totp';
import { expectNoA11yViolations } from './support/a11y';

// Passwords (R25, R26, Sprint 7 item 2, PW3), through the real UI and API: a student who forgot it sets a new one with
// the code emailed to them (read from the Development mail folder, route 34); a student changes it on Me; the
// administrator gives a throwaway staff account a new one, and that account changes its own from the rail's dialog.
// Five wrong passwords lock a student's sign-in (R30, D62), and a new password lifts the lock at once.
// Every run makes its own student and staff account and never touches a seeded account's password (the seed never resets
// one), so it re-runs on one database. Runs on a desktop and on a phone (playwright.config.ts).

/** The sign-in fails for these details: the page says so and stays. */
async function expectRefused(page: Page, account: { email: string; password: string }): Promise<void> {
  await fillSignIn(page, account);
  await expect(page.getByRole('alert')).toContainText('That email and password do not match an account.');
}

/** The staff rail's foot, behind Menu below 1024 px. */
async function openRail(page: Page): Promise<void> {
  if (isPhone(page) || (page.viewportSize()?.width ?? 1600) < 1024) await page.getByRole('button', { name: 'Menu', exact: true }).click();
}

test.describe('passwords', () => {
  test('a student who forgot the password asks for a code, sets a new password → signs in with it, not the old one', async ({ page }) => {
    const student = await registerNewStudent(page);
    const newPassword = 'e2e-reset-2026';
    await signOut(page, 'student');

    await page.getByRole('link', { name: 'Forgot your password?' }).click();
    await expect(page).toHaveURL(/\/forgot-password$/);
    await page.getByLabel('Email', { exact: true }).fill(student.email);
    await page.getByRole('button', { name: 'Send code' }).click();
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Check your email');
    await expect(page.getByText(`If ${student.email} has a student account`)).toBeVisible();
    await expectNoA11yViolations(page, 'forgot password, the code step');

    await page.getByLabel('Code', { exact: true }).fill(await latestCode(page.request, student.email));
    await page.getByLabel('New password', { exact: true }).fill(newPassword);
    await page.getByLabel('Confirm password', { exact: true }).fill(newPassword);
    await page.getByRole('button', { name: 'Set new password' }).click();
    await expect(page).toHaveURL(/\/sign-in\?reason=reset$/);
    await expect(page.getByRole('status')).toHaveText('Your password is changed. Sign in with the new one.');
    await expectNoA11yViolations(page, 'sign-in after a reset');

    await expectRefused(page, student);
    await fillSignIn(page, { email: student.email, password: newPassword });
    await expect(page).toHaveURL(/\/$/);
  });

  test('a student locked out by five wrong passwords follows the lock\'s link, sets a new password → signs in at once', async ({ page }) => {
    const student = await registerNewStudent(page);
    const newPassword = 'e2e-unlocked-2026';
    await signOut(page, 'student');
    for (let i = 0; i < 5; i++) {
      await fillSignIn(page, { email: student.email, password: `wrong-${i}` });
      // The page empties the password once the API has answered, so each try is counted before the next.
      await expect(page.getByLabel('Password', { exact: true })).toHaveValue('');
    }

    await fillSignIn(page, student);
    const alert = page.getByRole('alert');
    await expect(alert).toContainText('Too many wrong sign-ins. Try again in 15 minutes.');
    await expectNoA11yViolations(page, 'sign-in locked');
    await alert.getByRole('link', { name: 'Set a new password to sign in now' }).click();

    await expect(page).toHaveURL(/\/forgot-password$/);
    await page.getByLabel('Email', { exact: true }).fill(student.email);
    await page.getByRole('button', { name: 'Send code' }).click();
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Check your email');
    await page.getByLabel('Code', { exact: true }).fill(await latestCode(page.request, student.email));
    await page.getByLabel('New password', { exact: true }).fill(newPassword);
    await page.getByLabel('Confirm password', { exact: true }).fill(newPassword);
    await page.getByRole('button', { name: 'Set new password' }).click();
    await expect(page).toHaveURL(/\/sign-in\?reason=reset$/);
    await fillSignIn(page, { email: student.email, password: newPassword });
    await expect(page).toHaveURL(/\/$/);
  });

  test('a student changes the password on Me → the old one is refused, the new one signs in', async ({ page }) => {
    const student = await registerNewStudent(page);
    const newPassword = 'e2e-changed-2026';
    await goTo(page, 'Me');
    await page.getByRole('button', { name: 'Change password' }).click();
    const section = page.getByRole('dialog', { name: 'Change password' });

    await section.getByLabel('Current password', { exact: true }).fill('not-my-password');
    await section.getByLabel('New password', { exact: true }).fill(newPassword);
    await section.getByLabel('Confirm password', { exact: true }).fill(newPassword);
    await section.getByRole('button', { name: 'Change password' }).click();
    await expect(section.getByText('Your current password is not right.')).toBeVisible();
    await expectNoA11yViolations(page, 'Me, the current password refused');

    await section.getByLabel('Current password', { exact: true }).fill(student.password);
    await section.getByRole('button', { name: 'Change password' }).click();
    await expect(section.getByRole('status')).toContainText('Your password is changed.');
    await expectNoA11yViolations(page, 'Me, the password changed');
    await section.getByRole('button', { name: 'Close' }).click();

    await signOut(page, 'student');
    await expectRefused(page, student);
    await fillSignIn(page, { email: student.email, password: newPassword });
    await expect(page).toHaveURL(/\/$/);
  });

  test('the administrator resets a staff account it made → it signs in with the new password and changes its own in the rail', async ({ page }) => {
    const person = { name: `E2E Reset ${runId} (SYNTHETIC)`, email: `reset.${runId}.${Math.random().toString(36).slice(2, 6)}@canteen.example`, password: 'e2e-first-2026' };
    const reset = 'e2e-second-2026';
    const own = 'e2e-third-2026';
    await signInThroughPage(page, 'admin', { ...staff.admin, code: totpCode(staff.admin.totpSecret) });
    await page.getByRole('button', { name: 'Add a staff account' }).click();
    await page.getByLabel('Name', { exact: true }).fill(person.name);
    await page.getByLabel('Email', { exact: true }).fill(person.email);
    await page.getByLabel('First password', { exact: true }).fill(person.password);
    await page.getByRole('button', { name: 'Counter staff', exact: true }).click();
    await page.getByRole('button', { name: 'Add account' }).click();
    const row = page.getByRole('row').filter({ hasText: person.email });
    await expect(row).toBeVisible();

    await row.getByRole('button', { name: `Reset password for ${person.name}` }).click();
    const dialog = page.getByRole('dialog', { name: 'Reset password' });
    await expect(dialog).toContainText(person.name);
    await expectNoA11yViolations(page, 'the Reset password dialog');
    await dialog.getByLabel('New password', { exact: true }).fill(reset);
    await dialog.getByLabel('Confirm password', { exact: true }).fill(reset);
    await dialog.getByRole('button', { name: 'Set password' }).click();
    await expect(dialog).toBeHidden();
    await expect(page.getByRole('status')).toContainText(`${person.name} has a new password and is signed out.`);
    await signOut(page, 'staff');

    await page.goto('/staff/sign-in');
    await expectRefused(page, person);
    await fillSignIn(page, { email: person.email, password: reset });
    await expect(page).toHaveURL(/\/counter$/);

    await openRail(page);
    await page.getByRole('button', { name: 'Change password' }).click();
    const change = page.getByRole('dialog', { name: 'Change password' });
    await expect(change.getByLabel('Current password', { exact: true })).toBeVisible();
    await expectNoA11yViolations(page, 'the Change password dialog over the rail');
    await change.getByLabel('Current password', { exact: true }).fill(reset);
    await change.getByLabel('New password', { exact: true }).fill(own);
    await change.getByLabel('Confirm password', { exact: true }).fill(own);
    await change.getByRole('button', { name: 'Change password' }).click();
    await expect(change.getByRole('status')).toContainText('Your password is changed.');
    await change.getByRole('button', { name: 'Close' }).click();
    await expect(change).toBeHidden();

    // The rail is still open (on a phone, its drawer): Sign out is in view.
    await page.getByRole('button', { name: 'Sign out', exact: true }).click();
    await expect(page).toHaveURL(/\/staff\/sign-in$/);
    await expectRefused(page, { email: person.email, password: reset });
    await fillSignIn(page, { email: person.email, password: own });
    await expect(page).toHaveURL(/\/counter$/);
  });
});
