import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { CART_KEY, CART_SAVE_DELAY_MS, CartStore, OrderAgainResult } from './cart.store';
import { MenuDish, StudentOrder } from '../models/api.models';
import { useLanguage } from './language.store';
import { dish, placedOrder, problem, slot, studentOrder } from '../../../testing/api-fakes';
import { answerCart, loadCart } from '../../../testing/cart';

describe('CartStore', () => {
  let cart: CartStore;
  let http: HttpTestingController;

  beforeEach(() => {
    // The save waits CART_SAVE_DELAY_MS: the clock moves only when a spec moves it.
    vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] });
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    cart = TestBed.inject(CartStore);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    vi.useRealTimers();
    useLanguage('en');
    http.verify();
  });

  /** The saves sent so far (`PUT /api/v1/cart`), unanswered. */
  const saves = () => http.match(r => r.method === 'PUT' && r.url === '/api/v1/cart');

  it('given two portions left, when adding the dish three times, then the cart holds two', () => {
    const soup = dish({ portionsLeft: 2 });

    cart.add(soup);
    cart.add(soup);
    cart.add(soup);

    expect(cart.quantityOf(soup.id)).toBe(2);
    expect(cart.canAdd(soup)).toBe(false);
  });

  it('given ten portions left and a share of two, when adding the dish three times, then the cart holds two (R29)', () => {
    const soup = dish({ portionsLeft: 10, maxPerOrder: 2 });

    cart.add(soup);
    cart.add(soup);
    cart.add(soup);

    expect(cart.quantityOf(soup.id)).toBe(2);
    expect(cart.canAdd(soup)).toBe(false);
    expect(cart.atShare(soup)).toBe(true);
  });

  it('given a share above the portions left, when every portion is in the cart, then the stock stops it, not the share', () => {
    const soup = dish({ portionsLeft: 2, maxPerOrder: 8 });

    cart.add(soup);
    cart.add(soup);

    expect(cart.limitOf(soup)).toBe(2);
    expect(cart.atShare(soup)).toBe(false);
  });

  it('given two dishes, when adding them, then count and total add up', () => {
    const soup = dish({ price: 12.5 });
    const pasta = dish({ price: 20 });

    cart.add(soup);
    cart.add(soup);
    cart.add(pasta);

    expect(cart.count()).toBe(3);
    expect(cart.total()).toBe(45);
  });

  it('given one portion in the cart, when decrementing it, then the dish leaves the cart', () => {
    const soup = dish();
    cart.add(soup);

    cart.decrement(soup.id);

    expect(cart.items()).toEqual([]);
  });

  it('given a sold-out dish, when adding it, then the cart stays empty', () => {
    const soup = dish({ portionsLeft: 0 });

    cart.add(soup);

    expect(cart.count()).toBe(0);
  });

  it('given a full cart, when clearing it, then it is empty', () => {
    cart.add(dish());

    cart.clear();

    expect(cart.count()).toBe(0);
  });

  describe('what the cart says for a screen reader', () => {
    const soup = dish({ id: 'soup', name: 'Tomato soup' });

    it('given a dish, when it is added twice, then each time it says the dish and how many are on the ticket', () => {
      cart.add(soup);
      const first = cart.said();
      cart.add(soup);

      expect(first).toBe('Tomato soup: 1 on your ticket.');
      expect(cart.said()).toBe('Tomato soup: 2 on your ticket.');
    });

    it('given two of a dish, when one is taken off, then it says the one left', () => {
      cart.add(soup);
      cart.add(soup);

      cart.decrement(soup.id);

      expect(cart.said()).toBe('Tomato soup: 1 on your ticket.');
    });

    it('given one of a dish, when it is taken off, then it says the dish is off the ticket', () => {
      cart.add(soup);

      cart.decrement(soup.id);

      expect(cart.said()).toBe('Tomato soup: off your ticket.');
    });

    it('given a dish that is not in the cart, when it is taken off, then nothing is said', () => {
      cart.decrement(soup.id);

      expect(cart.said()).toBe('');
    });

    it('given something said, when the cart is cleared, then nothing is left to say', () => {
      cart.add(soup);

      cart.clear();

      expect(cart.said()).toBe('');
    });

    it('given something said, when another day opens, then nothing is left to say', () => {
      cart.add(soup);

      cart.forDate('2026-11-04', [soup]);
      answerCart(http, '2026-11-04');

      expect(cart.said()).toBe('');
    });
  });

  describe('the day\'s saved cart (D60)', () => {
    const soup = dish({ id: 'soup', price: 12.5 });
    const pasta = dish({ id: 'pasta', price: 20 });

    it('given a day, when the cart is made that day\'s, then it asks the API for the day\'s cart', () => {
      cart.forDate('2026-11-03', [soup]);

      const request = answerCart(http, '2026-11-03');

      expect(request.request.method).toBe('GET');
      expect(cart.date()).toBe('2026-11-03');
    });

    it('given a saved cart, when it loads, then the cart holds its dishes and window, matched to the menu', () => {
      cart.forDate('2026-11-03', [soup, pasta]);

      answerCart(http, '2026-11-03', [{ menuItemId: 'pasta', quantity: 2 }, { menuItemId: 'soup', quantity: 1 }], '12:15:00');

      expect(cart.items().map(item => [item.product.name, item.quantity])).toEqual([[pasta.name, 2], [soup.name, 1]]);
      expect(cart.total()).toBe(52.5);
      expect(cart.pickupStart()).toBe('12:15:00');
    });

    it('given a window chosen while the cart loads and none saved, when it loads, then the chosen window stays', () => {
      cart.forDate('2026-11-03', [soup], [slot('12:00')]);
      cart.keepPickupIn([slot('12:00')]);

      answerCart(http, '2026-11-03', [{ menuItemId: 'soup', quantity: 1 }]);

      expect(cart.pickupStart()).toBe('12:00:00');
    });

    it('given the saved window full now, when it loads, then the first window with a place is chosen', () => {
      cart.forDate('2026-11-03', [soup], [slot('12:00', { capacity: 1, booked: 1 }), slot('12:15')]);

      answerCart(http, '2026-11-03', [{ menuItemId: 'soup', quantity: 1 }], '12:00:00');

      expect(cart.pickupStart()).toBe('12:15:00');
    });

    it('given a saved dish no longer on the menu, when it loads, then it is left out', () => {
      cart.forDate('2026-11-03', [soup]);

      answerCart(http, '2026-11-03', [{ menuItemId: 'gone', quantity: 1 }, { menuItemId: 'soup', quantity: 1 }]);

      expect(cart.items().map(item => item.product.id)).toEqual(['soup']);
    });

    it('given a saved cart with more than is left, when it loads, then it keeps the saved quantity (the API decides on placing)', () => {
      const lastOne = dish({ id: 'last', portionsLeft: 1 });
      cart.forDate('2026-11-03', [lastOne]);

      answerCart(http, '2026-11-03', [{ menuItemId: 'last', quantity: 3 }]);

      expect(cart.quantityOf('last')).toBe(3);
      expect(cart.canAdd(lastOne)).toBe(false);
    });

    it('given a cart for a day, when made the cart of the same day, then it keeps its dishes and asks nothing', () => {
      loadCart(cart, http, '2026-11-03', [[soup, 1]]);

      cart.forDate('2026-11-03', [soup]);

      expect(cart.count()).toBe(1);
    });

    it('given a cart for a day, when made the cart of another day, then it is that day\'s cart', () => {
      loadCart(cart, http, '2026-11-03', [[soup, 1]], '12:15:00');

      cart.forDate('2026-11-04', [soup, pasta]);
      answerCart(http, '2026-11-04', [{ menuItemId: 'pasta', quantity: 1 }]);

      expect(cart.date()).toBe('2026-11-04');
      expect(cart.items().map(item => item.product.id)).toEqual(['pasta']);
      expect(cart.pickupStart()).toBe('');
    });

    it('given another day while the day\'s cart loads, when the first answer arrives, then it changes nothing', () => {
      cart.forDate('2026-11-03', [soup]);
      cart.forDate('2026-11-04', [soup]);

      answerCart(http, '2026-11-03', [{ menuItemId: 'soup', quantity: 1 }]);
      answerCart(http, '2026-11-04');

      expect(cart.date()).toBe('2026-11-04');
      expect(cart.items()).toEqual([]);
    });

    it('given a dish added while the day\'s cart loads, when the answer arrives, then the student\'s dish stays', () => {
      cart.forDate('2026-11-03', [soup, pasta]);
      cart.add(soup);

      answerCart(http, '2026-11-03', [{ menuItemId: 'pasta', quantity: 2 }]);

      expect(cart.items().map(item => [item.product.id, item.quantity])).toEqual([['soup', 1]]);
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);
      saves()[0].flush(null);
    });

    it('given the API cannot read the cart, when it loads, then the cart starts empty and says so', () => {
      cart.forDate('2026-11-03', [soup]);

      http.expectOne(r => r.url === '/api/v1/cart').flush(null, { status: 500, statusText: 'Server Error' });

      expect(cart.items()).toEqual([]);
      expect(cart.syncError()).toBe('Your saved ticket for this day could not be loaded, so it starts empty here. Reload the page to try again.');
    });

    it('given no day, when the cart is made the cart of no day, then it asks nothing', () => {
      loadCart(cart, http, '2026-11-03', [[soup, 1]]);

      cart.forDate('', []);

      expect(cart.date()).toBe('');
      expect(cart.count()).toBe(0);
    });
  });

  it('given a window chosen, when made the cart of another day, then no window is chosen', () => {
    loadCart(cart, http, '2026-11-03', [[dish(), 1]], '12:15:00');

    cart.forDate('2026-11-04', []);
    answerCart(http, '2026-11-04');

    expect(cart.pickupStart()).toBe('');
  });

  it('given a window chosen, when clearing, then no window is chosen', () => {
    cart.choosePickup('12:15:00');

    cart.clear();

    expect(cart.pickupStart()).toBe('');
  });

  it('given the chosen window still has places, when keeping it in the menu\'s windows, then it stays', () => {
    cart.choosePickup('12:15:00');

    cart.keepPickupIn([slot('12:00'), slot('12:15')]);

    expect(cart.pickupStart()).toBe('12:15:00');
  });

  it('given the chosen window filled up, when keeping it in the menu\'s windows, then the first free one is chosen', () => {
    cart.choosePickup('12:00:00');

    cart.keepPickupIn([slot('12:00', { capacity: 1, booked: 1 }), slot('12:15', { capacity: 1, booked: 1 }), slot('12:30')]);

    expect(cart.pickupStart()).toBe('12:30:00');
  });

  it('given every window full, when keeping the window, then none is chosen', () => {
    cart.choosePickup('12:00:00');

    cart.keepPickupIn([slot('12:00', { capacity: 1, booked: 1 })]);

    expect(cart.pickupStart()).toBe('');
  });

  it('given dishes and a window, when making the order, then it carries the day, the window, one line per dish and the page language', () => {
    const soup = dish({ id: 'soup' });
    const pasta = dish({ id: 'pasta' });
    loadCart(cart, http, '2026-11-03', [[soup, 2], [pasta, 1]], '12:15:00');
    useLanguage('ro');

    const order = cart.toOrder();

    expect(order).toEqual({
      menuDate: '2026-11-03', pickupStart: '12:15:00', lines: [{ menuItemId: 'soup', quantity: 2 }, { menuItemId: 'pasta', quantity: 1 }],
      language: 'ro', payment: 'AtCounter'
    });
  });

  describe('paying (R32, D66)', () => {
    const line = (quantity: number) => ({ menuItemId: 'soup', name: 'Soup', quantity, liked: null, unitPrice: 12.5 });

    it('given a new cart, when nothing was chosen, then it is paid at the counter', () => {
      expect(cart.payment()).toBe('AtCounter');
    });

    it('given the wallet chosen, when making the order, then it is sent, and an emptied cart forgets it', () => {
      cart.choosePayment('Wallet');
      const sent = cart.toOrder().payment;

      cart.clear();

      expect([sent, cart.payment()]).toEqual(['Wallet', 'AtCounter']);
    });

    it('given a wallet order changed after its dish became dearer, when a dish is added, then the kept one keeps its price, only the difference is due and the method stays', () => {
      const soup = dish({ id: 'soup', price: 15, portionsLeft: 5 });
      const pie = dish({ id: 'pie', price: 7.1 });
      cart.startChange(studentOrder({ payment: 'Wallet', total: 12.5, lines: [line(1)] }), [soup, pie]);

      cart.add(pie);
      cart.choosePayment('AtCounter');

      expect([cart.total(), cart.due(), cart.payment()]).toEqual([19.6, 7.1, 'Wallet']);
    });

    it('given a wallet order being changed, when a portion is taken off, then the due is negative: money back', () => {
      cart.startChange(studentOrder({ payment: 'Wallet', total: 25, lines: [line(2)] }), [dish({ id: 'soup', price: 12.5 })]);

      cart.decrement('soup');

      expect(cart.due()).toBe(-12.5);
    });
  });

  describe('changing a placed order (R20)', () => {
    const soup = dish({ id: 'soup', portionsLeft: 0 });
    const pasta = dish({ id: 'pasta', portionsLeft: 3 });
    const order = studentOrder({
      id: 'order-1', menuDate: '2026-11-03', pickupStart: '12:15:00',
      lines: [{ menuItemId: 'soup', name: 'Tomato soup', quantity: 2, liked: null, unitPrice: 12.5 }]
    });

    it('given a placed order, when starting to change it, then the cart holds its day, dishes and window', () => {
      const left = cart.startChange(order, [soup, pasta]);

      expect(left).toBe(0);
      expect(cart.date()).toBe('2026-11-03');
      expect(cart.pickupStart()).toBe('12:15:00');
      expect(cart.quantityOf('soup')).toBe(2);
      expect(cart.changing()?.orderId).toBe('order-1');
    });

    it('given a dish of the order no longer offered, when starting the change, then it is left out and counted', () => {
      const left = cart.startChange(order, [pasta]);

      expect(left).toBe(1);
      expect(cart.items()).toEqual([]);
    });

    it('given a sold-out dish the order holds, when adding it back after taking one off, then the order may keep its own portions', () => {
      cart.startChange(order, [soup, pasta]);
      cart.decrement('soup');

      cart.add(soup);
      cart.add(soup);

      expect(cart.quantityOf('soup')).toBe(2);
      expect(cart.ownPortions('soup')).toBe(2);
      expect(cart.canAdd(soup)).toBe(false);
    });

    it('given the order holds the last place of its window, when seen by the cart, then that window has a place for it', () => {
      cart.startChange(order, [soup]);

      const slots = cart.slotsFor([slot('12:00', { capacity: 1, booked: 1 }), slot('12:15', { capacity: 1, booked: 1 })]);

      expect(slots.map(window => window.booked)).toEqual([1, 0]);
    });

    it('given the order holds the last place of its window, when keeping the window, then it stays chosen', () => {
      cart.startChange(order, [soup]);

      cart.keepPickupIn([slot('12:00', { capacity: 5, booked: 0 }), slot('12:15', { capacity: 1, booked: 1 })]);

      expect(cart.pickupStart()).toBe('12:15:00');
    });

    it('given no change, when seen by the cart, then the windows are the API numbers', () => {
      const slots = [slot('12:15', { capacity: 1, booked: 1 })];

      expect(cart.slotsFor(slots)).toBe(slots);
    });

    it('given a change, when making it, then it carries the window and the full new lines, not the day', () => {
      cart.startChange(order, [soup, pasta]);
      cart.add(pasta);
      cart.choosePickup('12:00:00');

      const change = cart.toUpdate();

      expect(change).toEqual({ pickupStart: '12:00:00', lines: [{ menuItemId: 'soup', quantity: 2 }, { menuItemId: 'pasta', quantity: 1 }] });
    });

    it('given a change, when the cart moves to another day, then the change ends and the cart is empty', () => {
      cart.startChange(order, [soup]);

      cart.forDate('2026-11-04', [soup]);
      answerCart(http, '2026-11-04');

      expect(cart.changing()).toBeNull();
      expect(cart.items()).toEqual([]);
    });

    it('given a change, when clearing it, then the change ends', () => {
      cart.startChange(order, [soup]);

      cart.clear();

      expect(cart.changing()).toBeNull();
      expect(cart.ownPortions('soup')).toBe(0);
    });

    it('given a change, when checking out, then it sends PUT with the change and empties the cart', () => {
      cart.startChange(order, [soup, pasta]);
      let result: { orderId: string; changed: boolean } | undefined;

      cart.checkout().subscribe(sent => result = sent);
      const request = http.expectOne('/api/v1/orders/order-1');
      request.flush(placedOrder({ id: 'order-1' }));

      expect(request.request.method).toBe('PUT');
      expect(request.request.body).toEqual({ pickupStart: '12:15:00', lines: [{ menuItemId: 'soup', quantity: 2 }] });
      expect(result).toEqual({ orderId: 'order-1', changed: true });
      expect(cart.changing()).toBeNull();
      expect(cart.items()).toEqual([]);
    });

    it('given a change the API refuses, when checking out, then the cart keeps the change', () => {
      cart.startChange(order, [soup, pasta]);
      const refusal = problem('PickupSlot.Full', 409);
      let failed = false;

      cart.checkout().subscribe({ error: () => failed = true });
      http.expectOne('/api/v1/orders/order-1').flush(refusal.body, refusal.init);

      expect(failed).toBe(true);
      expect(cart.changing()?.orderId).toBe('order-1');
      expect(cart.quantityOf('soup')).toBe(2);
    });
  });

  it('given a new order, when checking out, then it sends POST and names the order as not changed', () => {
    loadCart(cart, http, '2026-11-03', [[dish({ id: 'soup' }), 1]], '12:00:00');
    let result: { orderId: string; changed: boolean } | undefined;

    cart.checkout().subscribe(sent => result = sent);
    const request = http.expectOne('/api/v1/orders');
    request.flush(placedOrder({ id: 'new-order' }));

    expect(request.request.method).toBe('POST');
    expect(result).toEqual({ orderId: 'new-order', changed: false });
    expect(cart.items()).toEqual([]);
  });

  describe('saved as the student changes it (D60)', () => {
    const soup = dish({ id: 'soup' });
    const pasta = dish({ id: 'pasta' });

    beforeEach(() => loadCart(cart, http, '2026-11-03', [], null));

    it('given a dish added, before the delay has passed, then nothing is sent', () => {
      cart.add(soup);

      vi.advanceTimersByTime(CART_SAVE_DELAY_MS - 1);

      expect(saves().length).toBe(0);
      vi.advanceTimersByTime(1);
      saves()[0].flush(null);
    });

    it('given several changes in a row, when the delay has passed after the last, then the whole cart is saved once', () => {
      cart.add(soup);
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS - 100);
      cart.add(soup);
      cart.add(pasta);
      cart.choosePickup('12:15:00');

      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);

      const sent = saves();
      expect(sent.length).toBe(1);
      expect(sent[0].request.body).toEqual({
        date: '2026-11-03', pickupStart: '12:15:00',
        lines: [{ menuItemId: 'soup', quantity: 2 }, { menuItemId: 'pasta', quantity: 1 }]
      });
      sent[0].flush(null);
    });

    it('given a dish and no window, when saved, then the window is null', () => {
      cart.add(soup);

      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);

      const [sent] = saves();
      expect(sent.request.body.pickupStart).toBeNull();
      sent.flush(null);
    });

    it('given the last dish taken off, when saved, then the cart is sent with no lines and no window, so the API deletes it', () => {
      cart.add(soup);
      cart.choosePickup('12:15:00');
      cart.decrement('soup');

      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);

      const [sent] = saves();
      expect(sent.request.body).toEqual({ date: '2026-11-03', pickupStart: null, lines: [] });
      sent.flush(null);
    });

    it('given the window kept or chosen for the student by the menu\'s numbers, then nothing is saved', () => {
      cart.keepPickupIn([slot('12:00')]);

      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);

      expect(cart.pickupStart()).toBe('12:00:00');
      expect(saves().length).toBe(0);
    });

    it('given a save on its way, when another change is due, then it waits for the answer and goes next', () => {
      cart.add(soup);
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);
      const [first] = saves();
      cart.add(pasta);
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);

      expect(saves().length).toBe(0);
      first.flush(null);

      const [second] = saves();
      expect(second.request.body.lines).toEqual([{ menuItemId: 'soup', quantity: 1 }, { menuItemId: 'pasta', quantity: 1 }]);
      second.flush(null);
    });

    it('given the API refuses the save, then the cart says so and keeps its dishes', () => {
      cart.add(soup);
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);
      const refusal = problem('Order.OrdersClosed', 422);

      saves()[0].flush(refusal.body, refusal.init);

      expect(cart.syncError()).toBe('Ordering for this day has closed: its orders can no longer be placed or changed. Pick a later day.');
      expect(cart.quantityOf('soup')).toBe(1);
    });

    it('given the API refuses a dish above the share, when saving, then the cart says to take fewer (R29)', () => {
      cart.add(soup);
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);
      const refusal = problem('Order.TooManyPortions', 422);

      saves()[0].flush(refusal.body, refusal.init);

      expect(cart.syncError()).toBe('One order can take only part of each dish, so others can order it too. Take fewer portions of it and try again.');
    });

    it('given the API fails with no code, when saving, then the cart says it is only on this device', () => {
      cart.add(soup);
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);

      saves()[0].flush(null, { status: 500, statusText: 'Server Error' });

      expect(cart.syncError()).toBe('Your ticket could not be saved, so it is only on this device for now. Your next change tries again.');
    });

    it('given a failed save, when the next one succeeds, then the message goes', () => {
      cart.add(soup);
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);
      saves()[0].error(new ProgressEvent('error'));
      cart.add(soup);
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);

      saves()[0].flush(null);

      expect(cart.syncError()).toBe('');
    });

    it('given a change waiting, when the cart moves to another day, then the change is saved for its own day at once', () => {
      cart.add(soup);

      cart.forDate('2026-11-04', [soup]);
      answerCart(http, '2026-11-04');

      const [sent] = saves();
      expect(sent.request.body).toEqual({ date: '2026-11-03', pickupStart: null, lines: [{ menuItemId: 'soup', quantity: 1 }] });
      sent.flush(null);
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);
      expect(saves().length).toBe(0);
    });

    it('given an earlier day\'s save refused after the cart moved on, then the new day shows no message', () => {
      cart.add(soup);
      cart.forDate('2026-11-04', [soup]);
      answerCart(http, '2026-11-04');

      saves()[0].error(new ProgressEvent('error'));

      expect(cart.syncError()).toBe('');
    });

    it('given a change waiting, when the order is placed, then the cart is not saved (placing deletes it, R28)', () => {
      cart.add(soup);
      cart.choosePickup('12:00:00');

      cart.checkout().subscribe();
      http.expectOne('/api/v1/orders').flush(placedOrder());
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);

      expect(saves().length).toBe(0);
    });

    it('given a change waiting, when the order is refused, then the cart is saved again', () => {
      cart.add(soup);
      cart.choosePickup('12:00:00');
      const refusal = problem('DailyMenu.SoldOut', 409);

      cart.checkout().subscribe({ error: () => undefined });
      http.expectOne('/api/v1/orders').flush(refusal.body, refusal.init);

      const [sent] = saves();
      expect(sent.request.body).toEqual({ date: '2026-11-03', pickupStart: '12:00:00', lines: [{ menuItemId: 'soup', quantity: 1 }] });
      sent.flush(null);
    });

    it('given a save on its way and a change queued behind it, when the order is placed, then the queued change is never sent (R28)', () => {
      cart.add(soup);
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);
      const [onItsWay] = saves();
      cart.add(pasta);
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);

      cart.checkout().subscribe();
      http.expectOne('/api/v1/orders').flush(placedOrder());
      onItsWay.flush(null);

      expect(saves().length).toBe(0);
    });

    it('given a save on its way and a change queued behind it, when the order is refused, then the cart is saved again', () => {
      cart.add(soup);
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);
      const [onItsWay] = saves();
      cart.add(pasta);
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);
      const refusal = problem('DailyMenu.SoldOut', 409);

      cart.checkout().subscribe({ error: () => undefined });
      http.expectOne('/api/v1/orders').flush(refusal.body, refusal.init);
      onItsWay.flush(null);

      const [sent] = saves();
      expect(sent.request.body.lines).toEqual([{ menuItemId: 'soup', quantity: 1 }, { menuItemId: 'pasta', quantity: 1 }]);
      sent.flush(null);
    });

    it('given nothing waiting, when the order is refused, then nothing is saved', () => {
      cart.add(soup);
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);
      saves()[0].flush(null);
      const refusal = problem('DailyMenu.SoldOut', 409);

      cart.checkout().subscribe({ error: () => undefined });
      http.expectOne('/api/v1/orders').flush(refusal.body, refusal.init);

      expect(saves().length).toBe(0);
    });

    it('given a change of a placed order, when the student changes it, then nothing is saved to the API', () => {
      const order = studentOrder({ id: 'order-1', menuDate: '2026-11-03', pickupStart: '12:15:00', lines: [{ menuItemId: 'soup', name: 'Soup', quantity: 1, liked: null, unitPrice: 12.5 }] });
      cart.startChange(order, [soup, pasta]);

      cart.add(pasta);
      cart.choosePickup('12:00:00');
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);

      expect(saves().length).toBe(0);
    });

    it('given a new order\'s change waiting, when a change of a placed order starts, then the waiting save is dropped', () => {
      cart.add(soup);
      const order = studentOrder({ id: 'order-1', menuDate: '2026-11-03', pickupStart: '12:15:00', lines: [{ menuItemId: 'soup', name: 'Soup', quantity: 1, liked: null, unitPrice: 12.5 }] });

      cart.startChange(order, [soup]);
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);

      expect(saves().length).toBe(0);
    });

    it('given a change waiting, when saving now (signing out), then it is sent at once and the answer comes back', () => {
      cart.add(soup);
      let done = false;

      cart.saveNow().subscribe(() => done = true);
      saves()[0].flush(null);

      expect(done).toBe(true);
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);
      expect(saves().length).toBe(0);
    });

    it('given a change waiting, when saving now fails, then it still answers', () => {
      cart.add(soup);
      let done = false;

      cart.saveNow().subscribe(() => done = true);
      saves()[0].error(new ProgressEvent('error'));

      expect(done).toBe(true);
    });

    it('given a save on its way, when saving now, then it answers only once that save has answered', () => {
      cart.add(soup);
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);
      const [onItsWay] = saves();
      let done = false;

      cart.saveNow().subscribe(() => done = true);
      expect(done).toBe(false);
      onItsWay.flush(null);

      expect(done).toBe(true);
    });

    it('given a save on its way and a change waiting, when saving now, then it answers once both have answered', () => {
      cart.add(soup);
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);
      const [first] = saves();
      cart.add(pasta);
      let done = false;

      cart.saveNow().subscribe(() => done = true);
      first.flush(null);
      expect(done).toBe(false);
      const [second] = saves();
      second.flush(null);

      expect(second.request.body.lines.length).toBe(2);
      expect(done).toBe(true);
    });

    it('given nothing waiting, when saving now, then it answers and sends nothing', () => {
      let done = false;

      cart.saveNow().subscribe(() => done = true);

      expect(done).toBe(true);
      expect(saves().length).toBe(0);
    });

    it('given a cart, when it is reset on sign-out, then it is empty here, with no day, and nothing is sent', () => {
      cart.add(soup);

      cart.reset();
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);

      expect(cart.count()).toBe(0);
      expect(cart.date()).toBe('');
      expect(saves().length).toBe(0);
    });

    it('given a reset, when the same day opens again, then its saved cart is asked for again', () => {
      cart.reset();

      cart.forDate('2026-11-03', [soup]);
      answerCart(http, '2026-11-03', [{ menuItemId: 'soup', quantity: 2 }]);

      expect(cart.quantityOf('soup')).toBe(2);
    });
  });

  describe('kept in this tab (D57, D60)', () => {
    /** A second store, as the app makes after a reload, reading what the first one kept. */
    function afterReload(): CartStore {
      TestBed.resetTestingModule();
      TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
      http = TestBed.inject(HttpTestingController);
      return TestBed.inject(CartStore);
    }

    it('given a new order\'s cart, when the app reloads, then only its day is kept and the day\'s cart is asked for again', () => {
      const soup = dish({ id: 'soup' });
      loadCart(cart, http, '2026-11-03', [[soup, 2]], '12:15:00');
      TestBed.tick();

      const reloaded = afterReload();
      reloaded.forDate('2026-11-03', [soup]);
      answerCart(http, '2026-11-03', [{ menuItemId: 'soup', quantity: 2 }], '12:15:00');

      expect(reloaded.date()).toBe('2026-11-03');
      expect(reloaded.quantityOf('soup')).toBe(2);
      expect(reloaded.pickupStart()).toBe('12:15:00');
    });

    it('given a new order\'s cart, when kept, then its dishes are not in the tab', () => {
      loadCart(cart, http, '2026-11-03', [[dish({ id: 'soup' }), 2]]);
      TestBed.tick();

      expect(JSON.parse(sessionStorage.getItem(CART_KEY)!)).toEqual({ items: [], date: '2026-11-03', pickup: '', change: null });
    });

    it('given a change of a placed order in progress, when the app reloads, then it is still a change of that order', () => {
      const soup = dish();
      const order = studentOrder({ id: 'order-1', menuDate: '2026-11-03', pickupStart: '12:30:00', lines: [{ menuItemId: soup.id, name: soup.name, quantity: 1, liked: null, unitPrice: 12.5 }] });
      cart.startChange(order, [soup]);
      cart.add(soup);
      TestBed.tick();

      const reloaded = afterReload();
      reloaded.forDate('2026-11-03', [soup]);

      expect(reloaded.changing()?.orderId).toBe('order-1');
      expect(reloaded.quantityOf(soup.id)).toBe(2);
      expect(reloaded.pickupStart()).toBe('12:30:00');
    });

    it('given a cart, when it is reset on sign-out, then nothing is kept', () => {
      loadCart(cart, http, '2026-11-03', [[dish(), 1]]);
      TestBed.tick();

      cart.reset();
      TestBed.tick();

      expect(sessionStorage.getItem(CART_KEY)).toBeNull();
    });

    for (const [what, kept] of [['not JSON', '{oops'], ['not a cart', '{"items":"soup"}'], ['null', 'null']]) {
      it(`given what is kept is ${what}, when the app starts, then the cart starts empty`, () => {
        sessionStorage.setItem(CART_KEY, kept);

        const reloaded = afterReload();

        expect(reloaded.count()).toBe(0);
        expect(reloaded.date()).toBe('');
      });
    }
  });

  describe('ordering a past order again (Sprint 9 item 1)', () => {
    const soup = dish({ id: 'soup', name: 'Tomato soup', portionsLeft: 10, maxPerOrder: 2 });
    const pasta = dish({ id: 'pasta', name: 'Pasta', portionsLeft: 10, maxPerOrder: 2 });
    const cake = dish({ id: 'cake', name: 'Cake', portionsLeft: 0, maxPerOrder: 2 });
    const past = (lines: [string, string | null, number][]) => studentOrder({
      id: 'past', menuDate: '2026-10-27', status: 'PickedUp',
      lines: lines.map(([menuItemId, name, quantity]) => ({ menuItemId, name, quantity, liked: null, unitPrice: 10 }))
    });
    const results: OrderAgainResult[] = [];
    const again = (order: StudentOrder, dishes: MenuDish[]) => cart.orderAgain(order, dishes).subscribe(result => results.push(result));

    beforeEach(() => { results.length = 0; });

    it('given the day\'s cart still loading, when ordering again, then nothing is added until the saved cart answers, and its dish stays', () => {
      cart.forDate('2026-11-03', [soup, pasta]);
      again(past([['pasta', 'Pasta', 1]]), [soup, pasta]);

      expect(cart.count()).toBe(0);
      answerCart(http, '2026-11-03', [{ menuItemId: 'soup', quantity: 1 }]);

      expect(cart.quantityOf('soup')).toBe(1);
      expect(cart.quantityOf('pasta')).toBe(1);
      expect(results).toEqual([{ added: 1, missing: [], fewer: [] }]);
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);
      saves()[0].flush(null);
    });

    it('given a dish already on the ticket, when ordering again, then it keeps the larger quantity and the whole cart is saved once', () => {
      loadCart(cart, http, '2026-11-03', [[soup, 1], [pasta, 2]]);

      again(past([['soup', 'Tomato soup', 2], ['pasta', 'Pasta', 1]]), [soup, pasta]);
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);

      const [save] = saves();
      expect(save.request.body.lines).toEqual([{ menuItemId: 'soup', quantity: 2 }, { menuItemId: 'pasta', quantity: 2 }]);
      expect(save.request.body.date).toBe('2026-11-03');
      save.flush(null);
    });

    it('given more than one order may take (R29), when ordering again, then the dish is capped and named as fewer', () => {
      loadCart(cart, http, '2026-11-03');

      again(past([['soup', 'Tomato soup', 3]]), [soup]);

      expect(cart.quantityOf('soup')).toBe(2);
      expect(results).toEqual([{ added: 1, missing: [], fewer: ['Tomato soup'] }]);
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);
      saves()[0].flush(null);
    });

    it('given a dish off the day\'s menu, one sold out and one no longer named, when ordering again, then they are left out by name', () => {
      loadCart(cart, http, '2026-11-03');

      again(past([['soup', 'Tomato soup', 1], ['pasta', 'Pasta', 1], ['cake', 'Cake', 1], ['gone', null, 1]]), [soup, cake]);

      expect(cart.quantityOf('soup')).toBe(1);
      expect(results).toEqual([{ added: 1, missing: ['Pasta', 'Cake', 'Menu item'], fewer: [] }]);
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);
      saves()[0].flush(null);
    });

    it('given a sold-out dish already on the saved ticket, when ordering again, then it stays and is named as fewer, not left out', () => {
      loadCart(cart, http, '2026-11-03', [[cake, 1]]);

      again(past([['cake', 'Cake', 2]]), [cake]);

      expect(cart.quantityOf('cake')).toBe(1);
      expect(results).toEqual([{ added: 1, missing: [], fewer: ['Cake'] }]);
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);
      saves()[0].flush(null);
    });

    it('given no dish of the order can be added, when ordering again, then the cart is unchanged and nothing is saved', () => {
      loadCart(cart, http, '2026-11-03', [[pasta, 1]]);

      again(past([['cake', 'Cake', 1]]), [pasta, cake]);
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);

      expect(results).toEqual([{ added: 0, missing: ['Cake'], fewer: [] }]);
      expect(cart.quantityOf('pasta')).toBe(1);
      expect(saves().length).toBe(0);
    });

    it('given the saved cart could not be read, when ordering again, then the order\'s dishes are still added', () => {
      cart.forDate('2026-11-03', [soup]);
      again(past([['soup', 'Tomato soup', 1]]), [soup]);

      const p = problem('Server.Error', 500);
      http.expectOne(r => r.url === '/api/v1/cart').flush(p.body, p.init);

      expect(cart.quantityOf('soup')).toBe(1);
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);
      saves()[0].flush(null);
    });

    it('given another day opened while the cart loads, when the first day answers, then nothing is added', () => {
      cart.forDate('2026-11-03', [soup]);
      again(past([['soup', 'Tomato soup', 1]]), [soup]);

      cart.forDate('2026-11-04', [soup]);
      answerCart(http, '2026-11-04');
      answerCart(http, '2026-11-03');

      expect(cart.count()).toBe(0);
      expect(results).toEqual([]);
    });

    it('given no day, when ordering again, then nothing is added', () => {
      again(past([['soup', 'Tomato soup', 1]]), [soup]);

      expect(results).toEqual([]);
    });
  });
});
