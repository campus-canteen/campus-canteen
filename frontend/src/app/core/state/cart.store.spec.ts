import { CartStore } from './cart.store';
import { dish } from '../../../testing/api-fakes';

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
});
