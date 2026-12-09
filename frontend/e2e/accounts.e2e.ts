import { expect, Page, test } from '@playwright/test';
import { staff } from './support/api';
import { enterCode, fillSignIn, sendDetails, signInThroughPage, signOut } from './support/auth';
import { totpCode } from './support/totp';
import { expectNoA11yViolations } from './support/a11y';

// Accounts through the pages (D42, Sprint 5 step B3): a student signs up with the code emailed to them (R23, R24, D53)
// from a page they asked for, cannot open the
// manager's area, signs out and back in; staff sign in to their own areas on their own page, and an account on another
// kind's page is pointed to its own (the administrator by the API, which asks for its code, R17). Runs on a desktop and on a phone (playwright.config.ts).
test.describe('accounts', () => {
  const heading = (page: Page) => page.getByRole('heading', { level: 1 });

  test('student: asked to sign in, signs up with a university email and its code, cannot open /manage, signs out and back in → the page asked for', async ({ page }) => {
    await page.goto('/orders');
    await expect(page).toHaveURL(/\/sign-in\?next=%2Forders$/);
    await expect(heading(page)).toHaveText('Sign in');

    await page.getByRole('link', { name: 'Create an account' }).click();
    await expect(heading(page)).toHaveText('Create an account');
    const student = await sendDetails(page, undefined, 'not-the-same-password');
    await expect(page.getByText('The passwords do not match.')).toBeVisible();
    await expect(page.getByLabel('Confirm password', { exact: true })).toHaveAttribute('aria-invalid', 'true');
    await expectNoA11yViolations(page, 'register with an error under a field');
    await expect(page).toHaveURL(/\/register$/);
    await page.getByRole('button', { name: 'Show password' }).first().click();
    await expect(page.getByLabel('Password', { exact: true })).toHaveAttribute('type', 'text');
    await sendDetails(page, { ...student, email: student.email.replace('@info.uaic.ro', '@student.example') });
    await expect(page.getByText('Students sign up with a university email')).toBeVisible();
    await sendDetails(page, student);
    await expect(page.getByText(student.email, { exact: true })).toBeVisible();
    await expectNoA11yViolations(page, 'register, the code step');
    await page.getByLabel('Code', { exact: true }).fill('000000');
    await page.getByRole('button', { name: 'Create account' }).click();
    await expect(page.getByText(/That code is not right|Too many wrong codes/)).toBeVisible();
    await expectNoA11yViolations(page, 'register, a code refused');
    await enterCode(page, student.email);
    await expect(page).toHaveURL(/\/$/);

    await page.goto('/manage');
    await expect(page).toHaveURL(/\/$/);
    await page.goto('/register');
    await expect(page).toHaveURL(/\/$/);

    await signOut(page, 'student');
    await expect(page).toHaveURL(/\/sign-in$/);
    await page.goto('/orders');
    await expect(page).toHaveURL(/\/sign-in\?next=%2Forders$/);
    await fillSignIn(page, { email: student.email, password: 'not-the-password' });
    await expect(page.getByRole('alert')).toContainText('That email and password do not match an account.');
    await expectNoA11yViolations(page, 'sign-in refused');
    await fillSignIn(page, student);
    await expect(page).toHaveURL(/\/orders$/);
    await expect(heading(page)).toHaveText('My orders');

    await signOut(page, 'student');
    await page.goto('/register');
    await sendDetails(page, student);
    await expect(page.getByText('An account with this email already exists.')).toBeVisible();
  });

  test('staff: the manager and counter staff sign in on the staff page to their areas, the administrator on its own', async ({ page }) => {
    await page.goto('/manage/menus');
    await expect(page).toHaveURL(/\/staff\/sign-in\?next=%2Fmanage%2Fmenus$/);
    await fillSignIn(page, staff.manager);
    await expect(page).toHaveURL(/\/manage\/menus$/);
    await page.goto('/');
    await expect(page).toHaveURL(/\/manage$/);
    await signOut(page, 'staff');
    await expect(page).toHaveURL(/\/staff\/sign-in$/);

    await fillSignIn(page, staff.counter);
    await expect(page).toHaveURL(/\/counter$/);
    await expect(heading(page)).toHaveText('Counter');
    await signOut(page, 'staff');

    await fillSignIn(page, staff.admin);
    await expect(page.getByRole('alert')).toContainText('This page is for the canteen manager and counter staff.');
    await expectNoA11yViolations(page, 'staff sign-in pointing to the administrator’s page');
    await page.getByRole('alert').getByRole('link', { name: 'Go to Administrator sign-in' }).click();
    await expect(heading(page)).toHaveText('Administrator sign-in');
    await fillSignIn(page, { ...staff.admin, code: totpCode(staff.admin.totpSecret) });
    await expect(page).toHaveURL(/\/admin$/);
    await expect(heading(page)).toHaveText('Staff accounts');
    await signOut(page, 'staff');
    await expect(page).toHaveURL(/\/admin\/sign-in$/);
  });

  test('a staff account on the students page is signed out again and pointed to the staff page', async ({ page }) => {
    await signInThroughPage(page, 'student', staff.manager);

    await expect(page.getByRole('alert')).toContainText('This page is for students.');
    await page.goto('/manage');
    await expect(page).toHaveURL(/\/staff\/sign-in$/);
  });
});
