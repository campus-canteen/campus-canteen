// Signing in the way a person does (README §8.5, Sprint 5 step B3): the register page for a new student, the three
// sign-in pages for everyone else, Sign out in Me or in the staff rail. Every student is new (a new email every call),
// so R11 never meets an earlier run's order and the tests stay re-runnable on one database. A student signs up with a
// university email and the code emailed to it (R23, R24, D53): the e2e API runs in Development, which writes its mail
// to a folder and gives the newest code back on GET /api/v1/dev/mail/latest-code, as a person reads their inbox.
import { APIRequestContext, expect, Page } from '@playwright/test';
import { runId } from './api';
import { goTo, isPhone } from './nav';

export type SignInPage = 'student' | 'staff' | 'admin';
const paths: Record<SignInPage, string> = { student: '/sign-in', staff: '/staff/sign-in', admin: '/admin/sign-in' };

/** A new student's details (SYNTHETIC), with a university email (R23). */
export function newStudent(): { email: string; name: string; password: string } {
  return { email: `e2e.${runId}.${Math.random().toString(36).slice(2, 8)}@info.uaic.ro`, name: 'E2E Student (SYNTHETIC)', password: 'e2e-student-2026' };
}

/** The newest sign-up code the API emailed to `email` (Development only, route 34). */
export async function latestCode(request: APIRequestContext, email: string): Promise<string> {
  const response = await request.get('/api/v1/dev/mail/latest-code', { params: { to: email } });
  expect(response.status(), `a code was emailed to ${email}`).toBe(200);
  return ((await response.json()) as { code: string }).code;
}

/**
 * Fills the register page's details (already open) and asks for the code. `confirm` types something else into *Confirm
 * password* (the default is the password). Labels are matched exactly: "Password" is also inside "Confirm password"
 * and the reveal button's "Show password".
 */
export async function sendDetails(page: Page, student = newStudent(), confirm = student.password): Promise<typeof student> {
  await page.getByLabel('Name', { exact: true }).fill(student.name);
  await page.getByLabel('Email', { exact: true }).fill(student.email);
  await page.getByLabel('Password', { exact: true }).fill(student.password);
  await page.getByLabel('Confirm password', { exact: true }).fill(confirm);
  await page.getByRole('button', { name: 'Send code' }).click();
  return student;
}

/** On the code step, types the newest code sent to `email` and creates the account, which signs in and opens the menu. */
export async function enterCode(page: Page, email: string): Promise<void> {
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Check your email');
  await page.getByLabel('Code', { exact: true }).fill(await latestCode(page.request, email));
  await page.getByRole('button', { name: 'Create account' }).click();
}

/** Both steps of the register page (already open): the details, then the code from the mail. */
export async function register(page: Page, student = newStudent()): Promise<typeof student> {
  await sendDetails(page, student);
  await enterCode(page, student.email);
  return student;
}

/** Opens the register page and creates a new student, who lands on the menu. */
export async function registerNewStudent(page: Page): Promise<{ email: string; name: string; password: string }> {
  await page.goto('/register');
  const student = await register(page);
  await expect(page).toHaveURL(/\/$/);
  return student;
}

/**
 * Fills the sign-in page that is open and signs in; `code` is the administrator's (`totpCode`, R17), shown with its
 * reveal button before signing in, as a person checks six digits typed off a phone.
 */
export async function fillSignIn(page: Page, account: { email: string; password: string; code?: string }): Promise<void> {
  await page.getByLabel('Email', { exact: true }).fill(account.email);
  await page.getByLabel('Password', { exact: true }).fill(account.password);
  if (account.code) {
    const code = page.getByLabel('Authenticator code', { exact: true });
    await code.fill(account.code);
    await page.getByRole('button', { name: 'Show code' }).click();
    await expect(code).toHaveAttribute('type', 'text');
    await expect(page.getByRole('button', { name: 'Hide code' })).toHaveAttribute('aria-pressed', 'true');
  }
  await page.getByRole('button', { name: 'Sign in', exact: true }).click();
}

/** Opens a sign-in page and signs in. */
export async function signInThroughPage(page: Page, which: SignInPage, account: { email: string; password: string }): Promise<void> {
  await page.goto(paths[which]);
  await fillSignIn(page, account);
}

/**
 * Sign out: in Me for a student, at the foot of the staff rail (behind Menu below 1024 px) for staff. Returns once a
 * sign-in page shows, which the app opens only after the API has answered: a `page.goto` while `POST /auth/sign-out`
 * is still running reloads the app and can cancel it, so the cookie stays and the next page still sees the account
 * (the accounts test's flake, F1).
 */
export async function signOut(page: Page, where: 'student' | 'staff'): Promise<void> {
  if (where === 'student') await goTo(page, 'Me');
  else if (isPhone(page) || (page.viewportSize()?.width ?? 1600) < 1024) await page.getByRole('button', { name: 'Menu', exact: true }).click();
  await page.getByRole('button', { name: 'Sign out', exact: true }).click();
  await expect(page).toHaveURL(/\/sign-in$/);
}
