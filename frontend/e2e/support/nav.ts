// Moving around the shells the way a person does on the viewport the test runs on (README §8.5): a phone has the bottom
// bar of four (My orders is in Me) and the staff rail behind a Menu button; a desktop shows every link.
import { Page } from '@playwright/test';

export const isPhone = (page: Page) => (page.viewportSize()?.width ?? 1600) < 768;

/** A place of the student's area by its link in the visible Student navigation. */
export async function goTo(page: Page, place: 'Menu' | 'Week' | 'Ticket' | 'Me' | 'My orders'): Promise<void> {
  if (place === 'My orders' && isPhone(page)) {
    await goTo(page, 'Me');
    await page.getByRole('main').getByRole('link', { name: 'My orders' }).click();
    return;
  }
  await page.getByRole('navigation', { name: 'Student' }).getByRole('link', { name: new RegExp(`^${place}\\b`) }).click();
}

/** A page of a staff area by its link in the rail, opening the rail first on a narrow screen. */
export async function goToStaffPage(page: Page, area: 'Manager' | 'Counter staff' | 'Administrator', link: string): Promise<void> {
  if (isPhone(page) || (page.viewportSize()?.width ?? 1600) < 1024) await page.getByRole('button', { name: 'Menu' }).click();
  await page.getByRole('navigation', { name: area }).getByRole('link', { name: link }).click();
}

/** The temporary area switch (until B3): in Me for a student, in the staff rail elsewhere. */
export async function switchArea(page: Page, area: 'Student' | 'Manager' | 'Counter staff' | 'Administrator'): Promise<void> {
  const areas = page.getByRole('navigation', { name: 'Areas' });
  if (!(await areas.isVisible())) {
    const menu = page.getByRole('button', { name: 'Menu' });
    if (await menu.isVisible()) await menu.click();
    else await goTo(page, 'Me');
  }
  await areas.getByRole('link', { name: area }).click();
}
