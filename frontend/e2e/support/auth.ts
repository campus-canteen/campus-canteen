// Signing in the way a person does (README §8.5, Sprint 5 step B3): the register page for a new student, the three
// sign-in pages for everyone else, Sign out in Me or in the staff rail. Every student is new (a new email every call),
// so R11 never meets an earlier run's order and the tests stay re-runnable on one database.
import { expect, Page } from '@playwright/test';
import { runId } from './api';
import { goTo, isPhone } from './nav';

export type SignInPage = 'student' | 'staff' | 'admin';
const paths: Record<SignInPage, string> = { student: '/sign-in', staff: '/staff/sign-in', admin: '/admin/sign-in' };

/** A new student's details (SYNTHETIC). */
export function newStudent(): { email: string; name: string; password: string } {
  return { email: `e2e.${runId}.${Math.random().toString(36).slice(2, 8)}@student.example`, name: 'E2E Student (SYNTHETIC)', password: 'e2e-student-2026' };
}

/** Fills the register page (already open) and creates the account, which signs in and opens the menu. */
export async function register(page: Page, student = newStudent()): Promise<typeof student> {
  await page.getByLabel('Name').fill(student.name);
  await page.getByLabel('Email').fill(student.email);
  await page.getByLabel('Password').fill(student.password);
  await page.getByRole('button', { name: 'Create account' }).click();
  return student;
}

/** Opens the register page and creates a new student, who lands on the menu. */
export async function registerNewStudent(page: Page): Promise<{ email: string; name: string; password: string }> {
  await page.goto('/register');
  const student = await register(page);
  await expect(page).toHaveURL(/\/$/);
  return student;
}

/** Fills the sign-in page that is open and signs in; `code` is the administrator's (`totpCode`, R17). */
export async function fillSignIn(page: Page, account: { email: string; password: string; code?: string }): Promise<void> {
  await page.getByLabel('Email').fill(account.email);
  await page.getByLabel('Password').fill(account.password);
  if (account.code) await page.getByLabel('Authenticator code').fill(account.code);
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
  await page.getByRole('button', { name: 'Sign out' }).click();
  await expect(page).toHaveURL(/\/sign-in$/);
}
