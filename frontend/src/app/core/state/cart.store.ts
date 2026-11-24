import { Injectable, computed, signal } from '@angular/core';
import { CartItem, IsoDate, IsoTime, MenuDish, PickupSlot, PlaceOrderRequest } from '../models/api.models';

/**
 * The student's cart for one menu day, with the pickup window chosen for it. It never holds more of a dish than the
 * portions left (R4). It lives at the root, so it survives moving between pages (the menu, the ticket); choosing another
 * day empties it.
 */
@Injectable({ providedIn: 'root' })
export class CartStore {
  private readonly itemsState = signal<CartItem[]>([]);
  private readonly dateState = signal<IsoDate>('');
  private readonly pickupState = signal<IsoTime | ''>('');
  readonly items = this.itemsState.asReadonly();
  /** The chosen pickup window's start; empty when none is chosen. */
  readonly pickupStart = this.pickupState.asReadonly();
  /** The menu day the cart is for; empty before a day is chosen. */
  readonly date = this.dateState.asReadonly();
  readonly count = computed(() => this.itemsState().reduce((sum, item) => sum + item.quantity, 0));
  readonly total = computed(() => this.itemsState().reduce((sum, item) => sum + item.product.price * item.quantity, 0));

  quantityOf(dishId: string): number {
    return this.itemsState().find(item => item.product.id === dishId)?.quantity ?? 0;
  }

  canAdd(dish: MenuDish): boolean {
    return this.quantityOf(dish.id) < dish.portionsLeft;
  }

  add(dish: MenuDish): void {
    if (!this.canAdd(dish)) return;
    this.itemsState.update(items => {
      const current = items.find(item => item.product.id === dish.id);
      return current
        ? items.map(item => item.product.id === dish.id ? { ...item, quantity: item.quantity + 1 } : item)
        : [...items, { product: dish, quantity: 1 }];
    });
  }

  decrement(dishId: string): void {
    this.itemsState.update(items => items
      .map(item => item.product.id === dishId ? { ...item, quantity: item.quantity - 1 } : item)
      .filter(item => item.quantity > 0));
  }

  /** Makes the cart the one for `date`: the same day keeps its dishes and window, another day starts empty. */
  forDate(date: IsoDate): void {
    if (date === this.dateState()) return;
    this.dateState.set(date);
    this.itemsState.set([]);
    this.pickupState.set('');
  }

  choosePickup(start: IsoTime): void { this.pickupState.set(start); }

  /**
   * Keeps the chosen window when it still has a free place in the menu's `slots` (the API's numbers, R3), else chooses
   * the first window with one, else none.
   */
  keepPickupIn(slots: PickupSlot[]): void {
    const free = slots.filter(slot => slot.booked < slot.capacity);
    if (free.some(slot => slot.start === this.pickupState())) return;
    this.pickupState.set(free[0]?.start ?? '');
  }

  /** The order this cart makes for its day: what `POST /api/v1/orders` receives (the API takes the student from the sign-in). */
  toOrder(): PlaceOrderRequest {
    return {
      menuDate: this.dateState(),
      pickupStart: this.pickupState(),
      lines: this.itemsState().map(item => ({ menuItemId: item.product.id, quantity: item.quantity }))
    };
  }

  /** Empties the cart and forgets the window, for the same day (after an order is placed, or on sign-out). */
  clear(): void {
    this.itemsState.set([]);
    this.pickupState.set('');
  }
}
