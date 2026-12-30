import { notificationLink, notificationText } from './notification-text';
import { notification } from '../../../testing/api-fakes';

describe('notificationText', () => {
  it('given a dish back, when worded, then it names the dish and the day and says nothing is held', () => {
    const text = notificationText(notification({ dishName: 'Ciorbă', menuDate: '2026-11-03' }), 'en-GB');

    expect(text).toBe('Ciorbă is back for Tue 3 Nov. No portion is held for you: the first to order gets it.');
  });

  it('given a reminder, when worded, then it names the cart’s day', () => {
    const text = notificationText(notification({ kind: 'CutoffReminder', dishName: null, menuItemId: null, menuDate: '2026-11-02' }), 'en-GB');

    expect(text).toBe('Your cart for Mon 2 Nov is saved but not ordered yet. Order it before the cutoff.');
  });

  it('given a card top-up, when worded, then the amount is in the locale’s format', () => {
    const text = notificationText(notification({ kind: 'TopUpCredited', menuDate: null, dishName: null, amount: 50 }), 'en-GB');

    expect(text).toBe('Your card top-up of 50.00 RON is in your wallet.');
  });

  it.each([
    ['CounterTopUp', 'The counter added 20.00 RON in cash to your wallet.'],
    ['CounterPayOut', 'The counter paid your whole balance out in cash: 20.00 RON.']
  ] as const)('given a %s, when worded and linked, then it says which way the money went and opens the wallet', (kind, expected) => {
    const moved = notification({ kind, menuDate: null, dishName: null, amount: 20 });

    expect(notificationText(moved, 'en-GB').replace(/\u00a0/g, ' ')).toBe(expected);
    expect(notificationLink(moved).path).toEqual(['/wallet']);
  });

  it('given a no-show at the counter, when worded, then it says only that it was not picked up', () => {
    const text = notificationText(notification({ kind: 'NoShowRecorded', dishName: null, orderId: 'order-1', amount: null }), 'en-GB');

    expect(text).toBe('Your order for Tue 3 Nov was not picked up.');
  });

  it('given a no-show paid from the wallet, when worded, then it says the charge is kept', () => {
    const text = notificationText(notification({ kind: 'NoShowRecorded', dishName: null, orderId: 'order-1', amount: 23.5 }), 'en-GB');

    expect(text).toBe('Your order for Tue 3 Nov was not picked up. The 23.50 RON paid from your wallet is not refunded.');
  });
});

describe('notificationLink', () => {
  it('given a dish back, when linked, then it opens the menu on its day', () => {
    expect(notificationLink(notification({ menuDate: '2026-11-03' }))).toEqual({ path: ['/'], queryParams: { day: '2026-11-03' }, label: 'See the menu' });
  });

  it('given a dish back without its values, when worded and linked, then it says what it can and opens the menu', () => {
    const bare = notification({ menuDate: null, dishName: null });

    expect(notificationText(bare, 'en-GB')).toBe(' is back for . No portion is held for you: the first to order gets it.');
    expect(notificationLink(bare)).toEqual({ path: ['/'], queryParams: undefined, label: 'See the menu' });
  });

  it('given a reminder, when linked, then it opens the ticket', () => {
    expect(notificationLink(notification({ kind: 'CutoffReminder' })).path).toEqual(['/ticket']);
  });

  it('given a card top-up, when linked, then it opens the wallet', () => {
    expect(notificationLink(notification({ kind: 'TopUpCredited' })).path).toEqual(['/wallet']);
  });

  it('given a no-show, when linked, then it opens the order', () => {
    expect(notificationLink(notification({ kind: 'NoShowRecorded', orderId: 'order-1' })).path).toEqual(['/orders', 'order-1']);
  });
});
