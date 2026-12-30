// Moving around the shells the way a person does on the viewport the test runs on (README §8.5): a phone has the bottom
// bar of four (My orders and Wallet are in Me) and the staff rail behind a Menu button; a desktop shows every link.
import { expect, Page } from '@playwright/test';

export const isPhone = (page: Page) => (page.viewportSize()?.width ?? 1600) < 768;

/** A place of the student's area by its link in the visible Student navigation. */
export async function goTo(page: Page, place: 'Menu' | 'Week' | 'Ticket' | 'Me' | 'My orders' | 'Wallet'): Promise<void> {
  if ((place === 'My orders' || place === 'Wallet') && (page.viewportSize()?.width ?? 1600) < 1024) {
    await goTo(page, 'Me');
    await page.getByRole('main').getByRole('link', { name: place }).click();
    return;
  }
  await page.getByRole('navigation', { name: 'Student' }).getByRole('link', { name: new RegExp(`^${place}\\b`) }).click();
}

/** A page of a staff area by its link in the rail, opening the rail first on a narrow screen. */
export async function goToStaffPage(page: Page, area: 'Manager' | 'Counter staff' | 'Administrator', link: string): Promise<void> {
  if (isPhone(page) || (page.viewportSize()?.width ?? 1600) < 1024) await page.getByRole('button', { name: 'Menu', exact: true }).click();
  await page.getByRole('navigation', { name: area }).getByRole('link', { name: link }).click();
}

/**
 * The ticket with its pickup windows: the menu's side panel on a desktop (nothing to do), the ticket page below 1024 px,
 * opened from the ticket bar above the bottom bar (which reads "Changing order, …" while an order is changed, R20).
 */
export async function openTicket(page: Page): Promise<void> {
  if ((page.viewportSize()?.width ?? 1600) >= 1024) return;
  await page.getByRole('link', { name: /^(Ticket|Changing order), \d+ dish.*RON/ }).click();
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Your ticket');
}
