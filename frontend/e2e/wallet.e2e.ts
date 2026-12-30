import { expect, Page, test } from '@playwright/test';
import { expectNoA11yViolations } from './support/a11y';
import { createDish, deleteMenu, freeMenuDates, publishMenu, runId, signInAsManager, staff } from './support/api';
import { registerNewStudent, signInThroughPage } from './support/auth';
import { goTo, openTicket } from './support/nav';
import { formatMenuDate } from '../src/app/core/time/canteen-time';

// The prepaid wallet (D66, UC-32 to UC-34) through the real UI and API: a new student's wallet is empty and the ticket
// does not offer it; the counter tops it up with cash; the student pays an order from it, cancels the order and has the
// money back; the counter pays the rest out. The student and the counter each have their own browser context. The test
// cancels its order and gives its menu day back (frontend-testing skill). Desktop and phone.
// The second test tops up by card (D67, UC-35) through the API's fake provider (Stripe:Mode Fake, Development), so it
// needs no Stripe account: its dialog asks for no card and pays at once.
test.describe('wallet', () => {
  let published = '';
  test.afterEach(async ({ request }) => {
    if (!published) return;
    await signInAsManager(request);
    await deleteMenu(request, published);
    published = '';
  });

  const balance = (page: Page) => page.locator('[data-balance]');
  const ticket = (page: Page) => page.locator('cc-cart-panel');

  test('top up at the counter, pay an order from the wallet, cancel it, pay the rest out → the balance follows each move', async ({ page, request, browser }) => {
    await signInAsManager(request);
    const [date] = await freeMenuDates(request, 1);
    const soup = await createDish(request, `Wallet soup ${runId}`, 'Soup', 12.5);
    await publishMenu(request, date, [soup.id], { portions: 10, capacity: 5 });
    published = date;

    const student = await registerNewStudent(page);
    await page.getByRole('button', { name: formatMenuDate(date) }).click();
    await page.locator('cc-product-card', { hasText: soup.name }).getByRole('button', { name: 'Add to cart' }).click();
    await openTicket(page);
    await expect(ticket(page).getByRole('radio', { name: 'My wallet' })).toBeDisabled();
    await expect(ticket(page)).toContainText('not enough for this order');
    await expectNoA11yViolations(page, 'the ticket with an empty wallet');

    const { viewport, isMobile, hasTouch, baseURL } = test.info().project.use;
    const counterContext = await browser.newContext({ viewport, isMobile, hasTouch, baseURL });
    const counter = await counterContext.newPage();
    await signInThroughPage(counter, 'staff', staff.counter);
    await counter.getByRole('button', { name: 'Top up', exact: true }).click();
    const topUp = counter.getByRole('dialog', { name: 'Top up a wallet' });
    await topUp.getByLabel('Student’s email').fill('nobody@info.uaic.ro');
    await topUp.getByLabel('Amount in RON').fill('20,50');
    await topUp.getByRole('button', { name: 'Top up' }).click();
    await expect(topUp.getByText('No student account has this email.')).toBeVisible();
    await expectNoA11yViolations(counter, 'the top-up dialog with an error');
    await topUp.getByLabel('Student’s email').fill(student.email);
    await topUp.getByRole('button', { name: 'Top up' }).click();
    await expect(topUp.getByRole('status')).toContainText(`${student.name}: 20.50 RON added. The wallet now holds 20.50 RON.`);

    await goTo(page, 'Wallet');
    await expect(balance(page)).toContainText('20.50 RON');
    await goTo(page, 'Menu');
    await page.getByRole('button', { name: formatMenuDate(date) }).click();
    await openTicket(page);
    await ticket(page).getByRole('radio', { name: 'My wallet' }).check();
    await expect(ticket(page)).toContainText('8.00 RON left after this order.');
    await expectNoA11yViolations(page, 'the ticket paid from the wallet');
    await page.getByRole('button', { name: /Place pre-order/ }).click();
    await expect(page.getByText('Lunch is on its way.')).toBeVisible();
    await expect(page.locator('[data-payment]')).toContainText('Paid from your wallet');
    await expect(page.locator('[data-payment]')).toContainText('12.50 RON');

    await goTo(page, 'Wallet');
    await expect(balance(page)).toContainText('8.00 RON');
    await goTo(page, 'My orders');
    const order = page.getByRole('row').filter({ hasText: formatMenuDate(date) });
    await order.getByRole('button', { name: 'Cancel order' }).click();
    await expect(page.getByText('its money to your wallet')).toBeVisible();

    await goTo(page, 'Wallet');
    await expect(balance(page)).toContainText('20.50 RON');
    const entries = page.locator('[data-entries] tbody tr');
    await expect(entries).toHaveText([/Refund.*\+12\.50/s, /Order paid.*\u221212\.50/s, /Top-up at the counter.*\+20\.50/s]);
    await expectNoA11yViolations(page, 'the wallet with its history');

    await topUp.getByRole('button', { name: 'Close' }).first().click();
    await counter.getByRole('button', { name: 'Pay out', exact: true }).click();
    const payOut = counter.getByRole('dialog', { name: 'Pay out a wallet' });
    await payOut.getByLabel('Student’s email').fill(student.email);
    await expectNoA11yViolations(counter, 'the payout dialog');
    await payOut.getByRole('button', { name: 'Pay out the whole balance' }).click();
    await expect(payOut.getByRole('status')).toContainText(`Hand 20.50 RON to ${student.name}.`);
    await counterContext.close();

    await page.goto('/notifications');
    const told = page.locator('[data-notifications] tbody tr');
    await expect(told).toHaveText([/paid your whole balance out in cash: 20\.50/, /added 20\.50.RON in cash to your wallet/]);
    await expectNoA11yViolations(page, 'the notifications of money moved at the counter');
    await told.first().getByRole('button', { name: /^Mark as read/ }).click();
    await expect(told.first()).toContainText('Read');
    await expect(told.last()).toContainText('New');
    await expect(page.locator('a[data-bell] [data-unread]')).toHaveText('1');
  });

  test('top up by card → the amount is checked, the dialog pays and the wallet has the money once', async ({ page }) => {
    await registerNewStudent(page);
    await goTo(page, 'Wallet');
    await page.getByLabel('Amount in RON').fill('5');
    await page.getByRole('button', { name: 'Continue to payment' }).click();
    await expect(page.getByText(/Enter an amount from 10\.00/)).toBeVisible();
    await expectNoA11yViolations(page, 'the card top-up with an error');

    await page.getByRole('button', { name: /^50.RON$/ }).click();
    await expect(page.getByLabel('Amount in RON')).toHaveValue('50');
    await page.getByLabel('Amount in RON').fill('50,50');
    await page.getByRole('button', { name: 'Continue to payment' }).click();
    const dialog = page.getByRole('dialog', { name: /^Top up 50\.50.RON$/ });
    await expect(dialog).toBeVisible();
    await expectNoA11yViolations(page, 'the card payment dialog');
    await page.keyboard.press('Escape');
    await expect(dialog).toBeHidden();
    await expect(balance(page)).toContainText('0.00 RON');
    await page.getByRole('button', { name: 'Continue to payment' }).click();
    await dialog.getByRole('button', { name: /^Pay 50\.50.RON$/ }).click();

    await expect(dialog).toBeHidden();
    await expect(page.locator('[data-paid]')).toContainText('Payment done.');
    await expect(balance(page)).toContainText('50.50 RON');
    await expect(page.locator('[data-entries] tbody tr')).toHaveText([/Top-up by card.*\+50\.50/s]);
    await expect(page).toHaveURL(/\/wallet$/);
    await expectNoA11yViolations(page, 'the wallet after a card top-up');
    await page.reload();
    await expect(balance(page)).toContainText('50.50 RON');
    await expect(page.getByText('Payment done.')).toHaveCount(0);
  });
});
