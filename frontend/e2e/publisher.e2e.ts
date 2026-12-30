import { expect, Page, test } from '@playwright/test';
import { expectNoA11yViolations } from './support/a11y';
import { createDish, deleteMenu, freeMenuDates, publishMenu, runId, settings, signInAsManager, staff } from './support/api';
import { fillSignIn, registerNewStudent, signInThroughPage, signOut } from './support/auth';
import { exportOf, saveCsv } from './support/download';
import { goToStaffPage } from './support/nav';
import { addDays, formatMenuDate } from '../src/app/core/time/canteen-time';

// The manager's flow through the real UI and API (README §8.5), on a desktop and a tablet: dishes added in Dishes and
// a duplicate name refused (R12), a menu published in Menus and refused the second time (R9), its report in Reports,
// and the student seeing it. The forecast (UC-10) answers from the API's history: on a fresh database there is none, so
// either outcome is accepted, as on Today, which shows today's menu only if one exists. The published menu is deleted
// afterwards: the flow runs on two viewports, and the 14 days a student sees must last two runs on one database. A
// menu published in Menus is also listed under Published menus (a table since UI4), edited in its expanded row,
// exported as CSV and deleted there with the second click (R14). Every staff table here with rows to export (Reports'
// dishes and windows, Dishes, Published menus) saves a file whose header and row match the table (EX2). The first dish
// gets a description and allergens through the chips (D49, AL2): the table lists them and the student's pan shows them.
// A second dish, made through the API, lets the report offer *Share*: the viewer's form (D54) says the table's numbers
// and is kept over a reload (CH3).
test.describe('publisher', () => {
  let published = '';
  /** The days the copy test still holds: given back here if it failed before deleting them in the UI. */
  let copies: string[] = [];
  test.afterEach(async ({ request }) => {
    if (!published && !copies.length) return;
    await signInAsManager(request);
    for (const date of [published, ...copies].filter(Boolean)) await deleteMenu(request, date);
    published = '';
    copies = [];
  });

  /** The dialog *Add a dish* opens; it closes once the dish is added and stays open when it is refused. */
  const addForm = async (page: Page) => {
    const form = page.getByRole('dialog', { name: 'Add a dish' });
    if (!(await form.isVisible())) await page.getByRole('button', { name: 'Add a dish', exact: true }).click();
    return form;
  };
  const addDish = async (page: Page, name: string, category: string, price: string) => {
    const form = await addForm(page);
    await form.getByLabel('Name').fill(name);
    await form.getByLabel('Category').fill(category);
    await form.getByLabel('Price (RON)').fill(price);
    await form.getByRole('button', { name: 'Add dish' }).click();
  };
  const heading = (page: Page) => page.getByRole('heading', { level: 1 });

  test('add dishes, publish a menu, read its report → the student sees the menu at once', async ({ page, request }) => {
    await signInAsManager(request);
    const [date] = await freeMenuDates(request, 1);
    const soup = `Publisher soup ${runId}`;
    const side = `Publisher side ${runId}`;
    await createDish(request, side, 'Main', 15);

    await page.goto('/manage/dishes');
    await fillSignIn(page, staff.manager);
    await expect(page).toHaveURL(/\/manage\/dishes$/);
    const form = await addForm(page);
    await form.getByLabel('Description', { exact: true }).fill('Lentils and carrots (SYNTHETIC)');
    await form.getByRole('button', { name: 'Celery', exact: true }).click();
    await form.getByRole('button', { name: 'Gluten', exact: true }).click();
    await expect(form.getByRole('button', { name: 'Celery', exact: true })).toHaveAttribute('aria-pressed', 'true');
    await addDish(page, soup, 'Soup', '12.5');
    await expect(page.getByText(`${soup} added. Put it on a menu in Menus.`)).toBeVisible();
    const dishRow = page.locator('table[data-dishes] tbody tr', { hasText: soup });
    await expect(dishRow.locator('[data-dish-allergens]')).toHaveText('Gluten, Celery');
    await expect(dishRow.locator('[data-dish-description]')).toHaveText('Lentils and carrots (SYNTHETIC)');
    await expect(form).toBeHidden();
    await addForm(page);
    await expect(form.getByRole('button', { name: 'Celery', exact: true })).toHaveAttribute('aria-pressed', 'false');
    await addDish(page, soup.toUpperCase(), 'Soup', '10');
    await expect(page.getByText('A dish with this name already exists.')).toBeVisible();
    await expect(page.getByText(`${soup.toUpperCase()} added`)).toHaveCount(0);
    await expectNoA11yViolations(page, 'Dishes with a name refused');
    await page.keyboard.press('Escape');

    await goToStaffPage(page, 'Manager', 'Menus');
    await expect(heading(page)).toHaveText('Menus');
    await page.getByLabel('Menu date').fill(date);
    await page.getByRole('button', { name: soup }).click();
    await page.getByRole('button', { name: side }).click();
    await expect(page.getByText(/Forecast: about \d+ portions|No forecast for this date/)).toBeVisible();
    await page.getByLabel('Portions per dish').fill('3');
    await page.getByRole('button', { name: 'Publish daily menu' }).click();
    await expect(page.getByText(`Daily menu for ${formatMenuDate(date)} published`)).toBeVisible();
    published = date;
    await page.getByRole('button', { name: 'Publish daily menu' }).click();
    await expect(page.getByText('A menu is already published for this date.')).toBeVisible();
    await expectNoA11yViolations(page, 'Menus with dishes chosen and a date refused');

    await goToStaffPage(page, 'Manager', 'Reports');
    await page.getByLabel('Report date').fill(date);
    await page.getByRole('button', { name: 'Show report' }).click();
    await expect(page.getByRole('heading', { name: formatMenuDate(date), level: 2 })).toBeVisible();
    const row = page.locator('table[data-dishes] tbody tr', { hasText: soup });
    // Dish, then cooked, left, ordered, to collect, picked up, no-show and turned away (UI3: a table at every width).
    await expect(row.locator('td')).toHaveText([soup, '3', '3', '0', '0', '0', '0', '0']);
    await expectNoA11yViolations(page, 'Reports, a day');
    const dishes = await saveCsv(page, exportOf(page, 'Portions per dish'));
    expect(dishes.name).toBe(`campuscanteen-report-dishes-${date}.csv`);
    expect(dishes.lines[0]).toBe('﻿Dish,Cooked,Left,Ordered,To collect,Picked up,No-show,Turned away');
    expect(dishes.lines).toContain(`${soup},3,3,0,0,0,0,0`);
    // The windows' first row as the table shows it (nobody booked yet, so the numbers read as in the file).
    const firstWindow = await page.getByRole('region', { name: 'Pickup windows', exact: true }).locator('tbody tr').first().locator('td').allTextContents();
    const windows = await saveCsv(page, exportOf(page, 'Pickup windows'));
    expect(windows.name).toBe(`campuscanteen-report-windows-${date}.csv`);
    expect(windows.lines[0]).toBe('﻿Window,Booked,Places');
    expect(windows.lines[1]).toBe(firstWindow.map(cell => cell.trim()).join(','));

    // The dishes as Share (D54): the donut's words give the table's numbers, 3 cooked of each; the form outlives a reload.
    const dishChart = page.locator('[aria-labelledby="report-dishes-heading"]');
    const dishForm = (name: string) => dishChart.locator(`[data-form="${name}"]`);
    await dishForm('share').click();
    await expect(dishForm('share')).toHaveAttribute('aria-checked', 'true');
    const drawing = dishChart.locator('cc-chart [role="img"]');
    await expect(drawing).toHaveAttribute('aria-label', /^Share of the portions cooked, 6 cooked: /);
    await expectNoA11yViolations(page, 'Reports, the dishes as Share');
    const said = await drawing.getAttribute('aria-label');
    expect(said).toContain(`${soup} 3 (50 %)`);
    expect(said).toContain(`${side} 3 (50 %)`);
    await expect(page.locator('table[data-dishes] tbody tr', { hasText: side }).locator('td').nth(1)).toHaveText('3');
    await page.reload();
    await page.getByLabel('Report date').fill(date);
    await page.getByRole('button', { name: 'Show report' }).click();
    await expect(dishForm('share')).toHaveAttribute('aria-checked', 'true');
    await dishForm('stacked').click();
    await expect(dishForm('stacked')).toHaveAttribute('aria-checked', 'true');

    // The same menu in a period ending on its day (RP2): its day a row, the dish's totals a row, both exported.
    const from = addDays(date, -1);
    await page.getByRole('button', { name: 'Period', exact: true }).click();
    await page.getByLabel('From', { exact: true }).fill(from);
    await page.getByLabel('To', { exact: true }).fill(date);
    await page.getByRole('button', { name: 'Show period' }).click();
    await expect(page.getByRole('heading', { name: `${formatMenuDate(from)} to ${formatMenuDate(date)}`, level: 2 })).toBeVisible();
    // Date, then cooked, ordered, picked up, no-show and turned away; nobody ordered, so only this menu's 3 are cooked.
    const day = page.locator('table[data-days] tbody tr', { hasText: formatMenuDate(date) });
    await expect(day.locator('td').first()).toHaveText(formatMenuDate(date));
    const periodDish = page.locator('table[data-period-dishes] tbody tr', { hasText: soup });
    // Nobody rated it (R31: no order of a published day can be picked up here), so Liked is a dash heard as Not rated.
    // Nobody ordered it either, so its 3 portions are leftover and wasted, with no no-show to price (Sprint 9 item 2).
    await expect(periodDish.locator('td')).toHaveText([soup, 'Soup', '1', '3', '0', '0', '0', '0', '3', '3', /^0\.00\sRON$/, '–Not rated']);
    await expect(page.locator('[data-waste-rate]')).toContainText('% of the portions cooked were wasted');
    await expectNoA11yViolations(page, 'Reports, a period');
    const periodDishes = await saveCsv(page, exportOf(page, 'Portions per dish over the period'));
    expect(periodDishes.name).toBe(`campuscanteen-period-dishes-${from}-${date}.csv`);
    expect(periodDishes.lines[0]).toBe('﻿Dish,Category,Days on menu,Cooked,Ordered,Picked up,No-show,Turned away,Leftover,Wasted,No-show value (RON),Thumbs up,Ratings');
    expect(periodDishes.lines).toContain(`${soup},Soup,1,3,0,0,0,0,3,3,0,0,0`);
    const periodDays = await saveCsv(page, exportOf(page, 'Portions per day'));
    expect(periodDays.name).toBe(`campuscanteen-period-days-${from}-${date}.csv`);
    expect(periodDays.lines[0]).toBe('﻿Date,Cooked,Ordered,Picked up,No-show,Turned away,Leftover,Wasted,No-show value (RON),' +
      'From wallets (RON),At the counter (RON),Refunded to wallets (RON),Kept from no-shows (RON)');
    expect(periodDays.lines.some(line => line.startsWith(`${date},`))).toBe(true);
    const takings = await saveCsv(page, exportOf(page, 'Takings'));
    expect(takings.name).toBe(`campuscanteen-period-takings-${from}-${date}.csv`);
    expect(takings.lines.some(line => line.startsWith('Taken in all,'))).toBe(true);

    await signOut(page, 'staff');
    await registerNewStudent(page);
    await page.getByRole('button', { name: formatMenuDate(date) }).click();
    await expect(page.locator('cc-product-card', { hasText: soup })).toContainText('3 left');
    await expect(page.locator('cc-product-card', { hasText: soup })).toContainText('Allergens: Gluten, Celery');
    await expect(page.locator('cc-product-card', { hasText: soup })).toContainText('Lentils and carrots (SYNTHETIC)');
  });

  test('Today, Forecast and a dish deactivated, reactivated and deleted → each answers from the API', async ({ page }) => {
    const stew = `Publisher stew ${runId}`;
    await signInThroughPage(page, 'staff', staff.manager);

    await expect(heading(page)).toHaveText('Today');
    await expect(page.getByText('No menu is published for today.').or(page.getByRole('heading', { name: 'Portions per dish' }))).toBeVisible();

    await goToStaffPage(page, 'Manager', 'Forecast');
    // Only the API's answer: the alert when there is too little history, else the history the forecast read. A
    // pattern on page text also matched the intro ("the next working days, from past orders").
    await expect(page.getByRole('alert').filter({ hasText: 'Not enough order history' }).or(page.getByText('History read', { exact: true }))).toBeVisible();
    await expectNoA11yViolations(page, 'Forecast, planning');
    await page.getByRole('button', { name: 'Accuracy', exact: true }).click();
    // How accurate it has been (FA2) answers on its own: the empty state on a fresh database, else the errors in words.
    const accuracy = page.getByRole('region', { name: 'How accurate it has been' });
    await expect(accuracy.getByText('Not enough days with orders to check it yet.', { exact: true })
      .or(accuracy.getByText(/^One working day ahead, the forecast was off by/))).toBeVisible();
    // Which forecaster misses least (route 69, D73) answers on its own too: the empty state, else the verdict in words.
    const backtest = page.getByRole('region', { name: 'Which forecaster misses least' });
    await expect(backtest.getByText('Not enough weeks with orders to compare yet.', { exact: true })
      .or(backtest.getByText(/missed least over these weeks/))).toBeVisible();
    await expectNoA11yViolations(page, 'Forecast as the API answered');

    await goToStaffPage(page, 'Manager', 'Dishes');
    await addDish(page, stew, 'Main', '19');
    await expect(page.getByText(`${stew} added.`)).toBeVisible();
    const dishes = await saveCsv(page, exportOf(page, 'All dishes'));
    expect(dishes.name).toBe('campuscanteen-dishes.csv');
    expect(dishes.lines[0]).toBe('﻿Dish,Category,Price (RON),Description,Allergens,Status');
    expect(dishes.lines).toContain(`${stew},Main,19,,No allergens listed,Active`);
    await page.getByRole('button', { name: `Deactivate ${stew}` }).click();
    await expect(page.getByText(`${stew} is deactivated`)).toBeVisible();
    await page.getByRole('button', { name: `Reactivate ${stew}` }).click();
    await expect(page.getByText(`${stew} is active again`)).toBeVisible();
    await page.getByRole('button', { name: `Delete ${stew}`, exact: true }).click();
    await expect(page.getByRole('button', { name: `Delete ${stew} for good` })).toBeVisible();
    await expectNoA11yViolations(page, 'Dishes, a delete waiting for its second click');
    await page.getByRole('button', { name: `Delete ${stew} for good` }).click();
    await expect(page.getByText(`${stew} deleted.`)).toBeVisible();
    await expect(page.getByRole('button', { name: `Edit ${stew}` })).toHaveCount(0);
  });

  test('a menu published in Menus → listed under Published menus, edited in its row, exported, deleted with the second click and gone', async ({ page, request }) => {
    await signInAsManager(request);
    const [date] = await freeMenuDates(request, 1);
    const salad = `Publisher salad ${runId}`;
    await createDish(request, salad, 'Side', 8);
    await signInThroughPage(page, 'staff', staff.manager);

    await goToStaffPage(page, 'Manager', 'Menus');
    await page.getByLabel('Menu date').fill(date);
    await page.getByRole('button', { name: salad }).click();
    await page.getByRole('button', { name: 'Publish daily menu' }).click();
    await expect(page.getByText(`Daily menu for ${formatMenuDate(date)} published`)).toBeVisible();
    published = date;

    // The menu's row group: its row, and its editor's row while it is open.
    const card = page.locator(`tbody[data-menu-date="${date}"]`);
    await expect(card).toContainText(salad);
    await expect(card).toContainText('Open');
    await expect(card).toContainText('12 windows');

    // Edit: fewer portions and the last window removed, saved; then that window added back with 6 places, saved.
    const label = formatMenuDate(date);
    const windowsOf = card.getByRole('list', { name: `Pickup windows of ${label}` });
    await card.getByRole('button', { name: `Edit the menu of ${label}` }).click();
    await card.getByLabel(`Portions of ${salad}`).fill('7');
    await expectNoA11yViolations(page, 'Menus, a menu’s editor open');
    await card.getByRole('button', { name: 'Remove the window at 14:45' }).click();
    await card.getByRole('button', { name: 'Save changes' }).click();
    await expect(page.getByText(`The menu of ${label} is saved.`)).toBeVisible();
    await expect(card.getByRole('list', { name: `Dishes of ${label}` })).toContainText('0 of 7');
    await expect(card).toContainText('11 windows');

    await card.getByRole('button', { name: `Edit the menu of ${label}` }).click();
    await card.getByLabel('Add a pickup window').selectOption({ label: '14:45 to 15:00' });
    await card.getByRole('button', { name: 'Add window' }).click();
    await card.getByLabel('Places at 14:45').fill('6');
    await card.getByRole('button', { name: 'Save changes' }).click();
    await expect(card).toContainText('12 windows');
    await card.getByText('Each window').click();
    await expect(windowsOf.getByRole('listitem')).toHaveCount(12);
    await expect(windowsOf.getByRole('listitem').last()).toHaveText(/14:45\s*0 of 6/);

    // Export CSV saves a row per menu and dish: this menu's salad, with its 7 portions.
    const file = await saveCsv(page, exportOf(page, 'Published menus'));
    expect(file.name).toMatch(/^campuscanteen-published-menus-\d{4}-\d{2}-\d{2}(-\d{4}-\d{2}-\d{2})?\.csv$/);
    expect(file.lines[0]).toBe('\uFEFFDate,Dish,Category,Ordered,Cooked');
    expect(file.lines).toContain(`${date},${salad},Side,0,7`);

    await card.getByRole('button', { name: `Delete the menu of ${formatMenuDate(date)}` }).click();
    await card.getByRole('button', { name: `Confirm delete of the menu of ${formatMenuDate(date)}` }).click();
    await expect(page.getByText(`The menu of ${formatMenuDate(date)} is deleted.`)).toBeVisible();
    published = '';
    await expect(card).toHaveCount(0);
  });

  // CP1: Copy to… on a published menu publishes the same dishes, portions and windows on a free day through
  // POST /daily-menus; a deactivated dish is left out and the row says so. A past day without a menu is the API's
  // refusal. Both menus are deleted in the UI after, so the run gives its two days back.
  test('a menu copied to a free day → both listed, the deactivated dish left out, then both deleted', async ({ page, request }) => {
    await signInAsManager(request);
    const [source, target] = await freeMenuDates(request, 2);
    const kept = await createDish(request, `Copy soup ${runId}`, 'Soup', 9);
    const gone = await createDish(request, `Copy pie ${runId}`, 'Dessert', 6);
    await publishMenu(request, source, [kept.id, gone.id], { portions: 4, capacity: 3, starts: ['12:00', '12:15', '12:30'] });
    copies = [source];
    const deactivated = await request.put(`/api/v1/menu-items/${gone.id}`, { data: { name: gone.name, category: gone.category, price: gone.price, isActive: false } });
    expect(deactivated.status(), 'deactivate the pie').toBe(200);
    const { today } = await settings(request);
    await signInThroughPage(page, 'staff', staff.manager);

    await goToStaffPage(page, 'Manager', 'Menus');
    // Long before any seeded history. Not yesterday: the other flows leave a menu on their own today (`todaysMenu`), so a
    // run that passes midnight, or a second one the next day on the same database, finds one there.
    await page.getByLabel('Copy from a past day', { exact: true }).fill(addDays(today, -400));
    await page.getByRole('button', { name: 'Show menu' }).click();
    await expect(page.getByText('There is no menu published for this day.')).toBeVisible();

    const from = page.locator(`tbody[data-menu-date="${source}"]`);
    await from.getByRole('button', { name: `Copy to another day: the menu of ${formatMenuDate(source)}` }).click();
    await expect(from.locator('[data-copy-left-out]')).toHaveText(/1 deactivated dish is left out/);
    await expect(from.locator('[data-copy-summary]')).toContainText('Dishes with their portions: 1. Pickup windows with their places: 3.');
    await expectNoA11yViolations(page, 'Menus, the copy form open');
    await from.getByLabel('Copy to', { exact: true }).fill(target);
    await from.getByRole('button', { name: 'Publish copy' }).click();
    await expect(page.getByText(`The menu is copied to ${formatMenuDate(target)}.`)).toBeVisible();
    copies = [source, target];

    const to = page.locator(`tbody[data-menu-date="${target}"]`);
    await expect(from).toContainText(kept.name);
    await expect(to.getByRole('list', { name: `Dishes of ${formatMenuDate(target)}` })).toHaveText(new RegExp(`${kept.name}\\s*0 of 4`));
    await expect(to).not.toContainText(gone.name);
    await expect(to).toContainText('3 windows');
    await expect(to).toContainText('0 of 9 places booked');

    for (const date of [source, target]) {
      const row = page.locator(`tbody[data-menu-date="${date}"]`);
      await row.getByRole('button', { name: `Delete the menu of ${formatMenuDate(date)}` }).click();
      await row.getByRole('button', { name: `Confirm delete of the menu of ${formatMenuDate(date)}` }).click();
      await expect(page.getByText(`The menu of ${formatMenuDate(date)} is deleted.`)).toBeVisible();
      await expect(row).toHaveCount(0);
      copies = copies.filter(item => item !== date);
    }
  });
});
