import { CartStore } from './cart.store';
import { dish, slot } from '../../../testing/api-fakes';

describe('CartStore', () => {
  let cart: CartStore;

  beforeEach(() => {
    cart = new CartStore();
  });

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
});
