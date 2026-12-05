import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { CART_KEY, CartStore } from './cart.store';
import { dish, placedOrder, problem, slot, studentOrder } from '../../../testing/api-fakes';

describe('CartStore', () => {
  let cart: CartStore;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    cart = TestBed.inject(CartStore);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('given two portions left, when adding the dish three times, then the cart holds two', () => {
    const soup = dish({ portionsLeft: 2 });

    cart.add(soup);
    cart.add(soup);
    cart.add(soup);

    expect(cart.quantityOf(soup.id)).toBe(2);
    expect(cart.canAdd(soup)).toBe(false);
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

  it('given a cart for a day, when made the cart of the same day, then it keeps its dishes', () => {
    cart.forDate('2026-11-03');
    cart.add(dish());

    cart.forDate('2026-11-03');

    expect(cart.count()).toBe(1);
    expect(cart.date()).toBe('2026-11-03');
  });

  it('given a cart for a day, when made the cart of another day, then it is empty and for that day', () => {
    cart.forDate('2026-11-03');
    cart.add(dish());

    cart.forDate('2026-11-04');

    expect(cart.count()).toBe(0);
    expect(cart.date()).toBe('2026-11-04');
  });

  it('given a window chosen, when made the cart of another day, then no window is chosen', () => {
    cart.forDate('2026-11-03');
    cart.choosePickup('12:15:00');

    cart.forDate('2026-11-04');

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

  it('given dishes and a window, when making the order, then it carries the day, the window and one line per dish', () => {
    const soup = dish({ id: 'soup' });
    const pasta = dish({ id: 'pasta' });
    cart.forDate('2026-11-03');
    cart.add(soup);
    cart.add(soup);
    cart.add(pasta);
    cart.choosePickup('12:15:00');

    const order = cart.toOrder();

    expect(order).toEqual({ menuDate: '2026-11-03', pickupStart: '12:15:00', lines: [{ menuItemId: 'soup', quantity: 2 }, { menuItemId: 'pasta', quantity: 1 }] });
  });

  describe('changing a placed order (R20)', () => {
    const soup = dish({ id: 'soup', portionsLeft: 0 });
    const pasta = dish({ id: 'pasta', portionsLeft: 3 });
    const order = studentOrder({
      id: 'order-1', menuDate: '2026-11-03', pickupStart: '12:15:00',
      lines: [{ menuItemId: 'soup', name: 'Tomato soup', quantity: 2 }]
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

      cart.forDate('2026-11-04');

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
    cart.forDate('2026-11-03');
    cart.add(dish({ id: 'soup' }));
    cart.choosePickup('12:00:00');
    let result: { orderId: string; changed: boolean } | undefined;

    cart.checkout().subscribe(sent => result = sent);
    const request = http.expectOne('/api/v1/orders');
    request.flush(placedOrder({ id: 'new-order' }));

    expect(request.request.method).toBe('POST');
    expect(result).toEqual({ orderId: 'new-order', changed: false });
    expect(cart.items()).toEqual([]);
  });

  describe('kept in this tab (D57)', () => {
    /** A second store, as the app makes after a reload, reading what the first one kept. */
    function afterReload(): CartStore {
      TestBed.resetTestingModule();
      TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
      http = TestBed.inject(HttpTestingController);
      return TestBed.inject(CartStore);
    }

    it('given dishes and a window in the cart, when the app reloads, then the cart has them again', () => {
      const soup = dish({ price: 12.5 });
      cart.forDate('2026-11-03');
      cart.add(soup);
      cart.add(soup);
      cart.choosePickup('12:15:00');
      TestBed.tick();

      const reloaded = afterReload();

      expect(reloaded.date()).toBe('2026-11-03');
      expect(reloaded.quantityOf(soup.id)).toBe(2);
      expect(reloaded.pickupStart()).toBe('12:15:00');
      expect(reloaded.total()).toBe(25);
    });

    it('given a change of a placed order in progress, when the app reloads, then it is still a change of that order', () => {
      const soup = dish();
      const order = studentOrder({ id: 'order-1', menuDate: '2026-11-03', pickupStart: '12:30:00', lines: [{ menuItemId: soup.id, name: soup.name, quantity: 1 }] });
      cart.startChange(order, [soup]);
      TestBed.tick();

      const reloaded = afterReload();

      expect(reloaded.changing()?.orderId).toBe('order-1');
      expect(reloaded.ownPortions(soup.id)).toBe(1);
    });

    it('given a cart, when it is emptied with nothing left of it, then nothing is kept', () => {
      cart.add(dish());
      TestBed.tick();

      cart.clear();
      cart.forDate('');
      TestBed.tick();

      expect(sessionStorage.getItem(CART_KEY)).toBeNull();
    });

    it('given a cart, when it is cleared on sign-out, then a reload finds it empty', () => {
      cart.forDate('2026-11-03');
      cart.add(dish());
      TestBed.tick();

      cart.clear();
      TestBed.tick();
      const reloaded = afterReload();

      expect(reloaded.count()).toBe(0);
      expect(reloaded.changing()).toBeNull();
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
});
