import { expect, test } from '@playwright/test';
import { createDish, runId, settings, signInAsManager, staff } from './support/api';
import { fillSignIn, signInThroughPage, signOut } from './support/auth';
import { exportOf, saveCsv } from './support/download';
import { totpCode } from './support/totp';
import { expectNoA11yViolations } from './support/a11y';
import { goToStaffPage } from './support/nav';
import { addDays } from '../src/app/core/time/canteen-time';

// The administrator's staff accounts (R17, R18, Sprint 5 step B4b), through the real UI and API: sign in with the
// authenticator code, add a counter staff account, move it to manager, deactivate it, export the list, and that account
// is then refused at the staff sign-in page. Every run adds a new account (the email carries the run id), so it re-runs
// on one database. Then the forecast log's download (EX2): the API's file for the default 30 days, whatever it holds
// (a fresh database has no forecast yet), and its refusal shown. Then the audit log (R45): a dish the manager adds through
// the API is there, by the manager, and in the CSV. Runs on a desktop and on a phone (playwright.config.ts).
test.describe('admin', () => {
  test('the administrator adds a staff account, changes its role and deactivates it → it cannot sign in', async ({ page }) => {
    const person = { name: `E2E Cook ${runId} (SYNTHETIC)`, email: `cook.${runId}.${Math.random().toString(36).slice(2, 6)}@canteen.example`, password: 'e2e-cook-2026' };
    const row = page.getByRole('row').filter({ hasText: person.email });

    await signInThroughPage(page, 'admin', { ...staff.admin, code: totpCode(staff.admin.totpSecret) });
    await expect(page).toHaveURL(/\/admin$/);
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Staff accounts');
    await expect(page.getByRole('row').filter({ hasText: staff.manager.email })).toBeVisible();

    await page.getByRole('button', { name: 'Add a staff account' }).click();
    await page.getByLabel('Name').fill(person.name);
    await page.getByLabel('Email').fill(person.email);
    await page.getByLabel('First password', { exact: true }).fill(person.password);
    await page.getByRole('button', { name: 'Counter staff', exact: true }).click();
    await page.getByRole('button', { name: 'Add account' }).click();
    await expect(page.getByRole('status')).toContainText(`${person.name} can now sign in at Staff sign-in as counter staff.`);
    await expect(row).toContainText('Counter staff');
    await expect(row).toContainText('Active');
    await expectNoA11yViolations(page, 'staff accounts after adding one');

    await row.getByRole('button', { name: `Make manager: ${person.name}` }).click();
    await expect(row).toContainText('Manager');
    await row.getByRole('button', { name: `Deactivate ${person.name}` }).click();
    await expect(page.getByRole('status')).toContainText(`${person.name} is deactivated and signed out.`);
    await expect(row).toContainText('Deactivated');
    await expect(row.getByRole('button', { name: `Reactivate ${person.name}` })).toBeVisible();

    const accounts = await saveCsv(page, exportOf(page, 'Staff accounts'));
    expect(accounts.name).toBe('campuscanteen-staff-accounts.csv');
    expect(accounts.lines[0]).toBe('﻿Name,Email,Role,Status');
    expect(accounts.lines).toContain(`${person.name},${person.email},Manager,Deactivated`);

    await signOut(page, 'staff');
    await expect(page).toHaveURL(/\/admin\/sign-in$/);
    await page.goto('/staff/sign-in');
    await fillSignIn(page, person);
    await expect(page.getByRole('alert')).toContainText('That email and password do not match an account.');
    await expect(page).toHaveURL(/\/staff\/sign-in$/);
  });

  test('the administrator downloads the forecast log of the last 30 days → the API\'s CSV, and a reversed range is refused', async ({ page, request }) => {
    const today = (await settings(request)).today;
    const from = addDays(today, -29);
    await signInThroughPage(page, 'admin', { ...staff.admin, code: totpCode(staff.admin.totpSecret) });
    const section = page.getByRole('region', { name: 'Forecast log' });

    await expect(section.getByLabel('From')).toHaveValue(from);
    await expect(section.getByLabel('To')).toHaveValue(today);
    const log = await saveCsv(page, section.getByRole('button', { name: 'Download CSV' }));
    expect(log.name).toBe(`campuscanteen-forecast-log-${from}-${today}.csv`);
    expect(log.lines[0]).toMatch(/^\uFEFFId,AtUtc,Days,/);
    await expect(section.getByRole('status')).toHaveText(`Saved ${log.name}.`);

    await section.getByLabel('From').fill(addDays(today, 1));
    await section.getByRole('button', { name: 'Download CSV' }).click();
    await expect(section.getByRole('alert')).toContainText('from on or before to');
    await expectNoA11yViolations(page, 'the forecast log refused');
  });

  test('the manager adds a dish → the administrator sees it in the audit log, by the manager, and exports it', async ({ page, request }) => {
    const today = (await settings(request)).today;
    const from = addDays(today, -29);
    await signInAsManager(request);
    const dish = await createDish(request, `Audit soup ${runId} ${Math.random().toString(36).slice(2, 6)} (SYNTHETIC)`, 'Soup', 9.5);
    await signInThroughPage(page, 'admin', { ...staff.admin, code: totpCode(staff.admin.totpSecret) });
    await expect(page).toHaveURL(/\/admin$/);

    await goToStaffPage(page, 'Administrator', 'Audit log');
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Audit log');
    await expect(page.getByLabel('From', { exact: true })).toHaveValue(from);
    await expect(page.getByLabel('To', { exact: true })).toHaveValue(today);
    const row = page.getByRole('row').filter({ hasText: dish.name });
    await expect(row).toContainText(`Added the dish ${dish.name} at 9.50\u00a0RON.`);
    await expect(row).toContainText(staff.manager.email);

    const log = await saveCsv(page, page.getByRole('button', { name: 'Export CSV' }));
    expect(log.name).toBe(`campuscanteen-audit-log-${from}-${today}.csv`);
    expect(log.lines[0]).toBe('\uFEFFId,AtUtc,Action,ActorId,ActorName,ActorEmail,TargetId,TargetLabel,TargetEmail,Amount,PreviousAmount,Role,IsActive');
    expect(log.lines.some(line => line.includes(`,DishCreated,`) && line.includes(dish.name) && line.includes(',9.50,'))).toBe(true);
    await expect(page.getByRole('status')).toHaveText(`Saved ${log.name}.`);

    await page.getByLabel('From', { exact: true }).fill(addDays(today, 1));
    await page.getByRole('button', { name: 'Show', exact: true }).click();
    await expect(page.getByRole('alert')).toHaveText('Choose a first and a last day, the first on or before the last, at most 366 days in all.');
    await expectNoA11yViolations(page, 'the audit log refused');
  });
});
