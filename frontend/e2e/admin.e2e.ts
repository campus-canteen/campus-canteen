import { expect, test } from '@playwright/test';
import { runId, staff } from './support/api';
import { fillSignIn, signInThroughPage, signOut } from './support/auth';
import { totpCode } from './support/totp';

// The administrator's staff accounts (R17, R18, Sprint 5 step B4b), through the real UI and API: sign in with the
// authenticator code, add a counter staff account, move it to manager, deactivate it, and that account is then refused
// at the staff sign-in page. Every run adds a new account (the email carries the run id), so it re-runs on one database.
// Runs on a desktop and on a phone (playwright.config.ts).
test.describe('admin', () => {
  test('the administrator adds a staff account, changes its role and deactivates it → it cannot sign in', async ({ page }) => {
    const person = { name: `E2E Cook ${runId} (SYNTHETIC)`, email: `cook.${runId}.${Math.random().toString(36).slice(2, 6)}@canteen.example`, password: 'e2e-cook-2026' };
    const row = page.getByRole('row').filter({ hasText: person.email });

    await signInThroughPage(page, 'admin', { ...staff.admin, code: totpCode(staff.admin.totpSecret) });
    await expect(page).toHaveURL(/\/admin$/);
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Staff accounts');
    await expect(page.getByRole('row').filter({ hasText: staff.manager.email })).toBeVisible();

    await page.getByLabel('Name').fill(person.name);
    await page.getByLabel('Email').fill(person.email);
    await page.getByLabel('First password').fill(person.password);
    await page.getByRole('button', { name: 'Counter staff', exact: true }).click();
    await page.getByRole('button', { name: 'Add account' }).click();
    await expect(page.getByRole('status')).toContainText(`${person.name} can now sign in at Staff sign-in as counter staff.`);
    await expect(row).toContainText('Counter staff');
    await expect(row).toContainText('Active');

    await row.getByRole('button', { name: `Make ${person.name} manager` }).click();
    await expect(row).toContainText('Manager');
    await row.getByRole('button', { name: `Deactivate ${person.name}` }).click();
    await expect(page.getByRole('status')).toContainText(`${person.name} is deactivated and signed out.`);
    await expect(row).toContainText('Deactivated');
    await expect(row.getByRole('button', { name: `Reactivate ${person.name}` })).toBeVisible();

    await signOut(page, 'staff');
    await expect(page).toHaveURL(/\/admin\/sign-in$/);
    await page.goto('/staff/sign-in');
    await fillSignIn(page, person);
    await expect(page.getByRole('alert')).toContainText('That email and password do not match an account.');
    await expect(page).toHaveURL(/\/staff\/sign-in$/);
  });
});
