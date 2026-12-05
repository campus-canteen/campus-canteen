import { Injectable, computed, effect, inject, signal } from '@angular/core';
import { Observable, map } from 'rxjs';
import { OrdersApiService } from '../api/orders-api.service';
import {
  CartItem, Guid, IsoDate, IsoTime, MenuDish, PickupSlot, PlaceOrderRequest, StudentOrder, UpdateOrderRequest
} from '../models/api.models';

/** Where the cart is kept for this tab (D57): `sessionStorage`, so it survives the reload a language switch makes. */
export const CART_KEY = 'cc.cart';

/** What is kept: the whole state, read back as it was. */
interface SavedCart {
  items: CartItem[];
  date: IsoDate;
  pickup: IsoTime | '';
  change: OrderChange | null;
}

/** The placed order the cart is changing (R20): what it held when the change started. */
export interface OrderChange {
  orderId: Guid;
  pickupStart: IsoTime;
  lines: { menuItemId: Guid; quantity: number }[];
}

/**
 * The student's cart for one menu day, with the pickup window chosen for it. It never holds more of a dish than the
 * portions left (R4). It lives at the root, so it survives moving between pages (the menu, the ticket); choosing another
 * day empties it. While it changes a placed order (`startChange`, R20), the order's own portions and its place in its
 * window count as available, since the order gives them back when it changes; the API decides.
 * The state is kept in this tab's `sessionStorage` and read back when the app starts, so a reload (the language switch,
 * D57) keeps the cart and a change in progress; closing the tab or signing out (`clear`) empties it.
 */
@Injectable({ providedIn: 'root' })
export class CartStore {
  private readonly ordersApi = inject(OrdersApiService);
  private readonly saved = readSaved();
  private readonly itemsState = signal<CartItem[]>(this.saved?.items ?? []);
  private readonly dateState = signal<IsoDate>(this.saved?.date ?? '');
  private readonly pickupState = signal<IsoTime | ''>(this.saved?.pickup ?? '');
  private readonly changeState = signal<OrderChange | null>(this.saved?.change ?? null);
  readonly items = this.itemsState.asReadonly();
  /** The chosen pickup window's start; empty when none is chosen. */
  readonly pickupStart = this.pickupState.asReadonly();
  /** The menu day the cart is for; empty before a day is chosen. */
  readonly date = this.dateState.asReadonly();
  /** The placed order being changed, or null when the cart makes a new order. */
  readonly changing = this.changeState.asReadonly();
  readonly count = computed(() => this.itemsState().reduce((sum, item) => sum + item.quantity, 0));
  readonly total = computed(() => this.itemsState().reduce((sum, item) => sum + item.product.price * item.quantity, 0));

  constructor() {
    effect(() => {
      const cart: SavedCart = { items: this.itemsState(), date: this.dateState(), pickup: this.pickupState(), change: this.changeState() };
      try {
        if (!cart.items.length && !cart.date && !cart.change) sessionStorage.removeItem(CART_KEY);
        else sessionStorage.setItem(CART_KEY, JSON.stringify(cart));
      } catch { /* storage unavailable or full: the cart lasts until the page reloads */ }
    });
  }

  quantityOf(dishId: string): number {
    return this.itemsState().find(item => item.product.id === dishId)?.quantity ?? 0;
  }

  /** The portions of `dishId` the order being changed already holds: they are the student's to keep. */
  ownPortions(dishId: string): number {
    return this.changeState()?.lines.find(line => line.menuItemId === dishId)?.quantity ?? 0;
  }

  canAdd(dish: MenuDish): boolean {
    return this.quantityOf(dish.id) < dish.portionsLeft + this.ownPortions(dish.id);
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

  /**
   * Makes the cart the one for `date`: the same day keeps its dishes and window, another day starts empty (and stops
   * changing an order, which stays as it was).
   */
  forDate(date: IsoDate): void {
    if (date === this.dateState()) return;
    this.dateState.set(date);
    this.itemsState.set([]);
    this.pickupState.set('');
    this.changeState.set(null);
  }

  /**
   * Starts changing `order` (R20): its day, its dishes as they are on the menu (`dishes`, the API's numbers) and its
   * window. A dish no longer among `dishes` (deactivated since) is left out, and saving would drop it from the order:
   * the answer is how many lines were left out, so the page can say so.
   */
  startChange(order: StudentOrder, dishes: MenuDish[]): number {
    this.dateState.set(order.menuDate);
    this.pickupState.set(order.pickupStart);
    this.changeState.set({
      orderId: order.id,
      pickupStart: order.pickupStart,
      lines: order.lines.map(line => ({ menuItemId: line.menuItemId, quantity: line.quantity }))
    });
    const items = order.lines.flatMap(line => {
      const dish = dishes.find(candidate => candidate.id === line.menuItemId);
      return dish ? [{ product: dish, quantity: line.quantity }] : [];
    });
    this.itemsState.set(items);
    return order.lines.length - items.length;
  }

  choosePickup(start: IsoTime): void { this.pickupState.set(start); }

  /**
   * The menu's `slots` as this cart sees them: while an order is changed, the place it holds in its own window is free
   * for it (the API's numbers count it as booked).
   */
  slotsFor(slots: PickupSlot[]): PickupSlot[] {
    const own = this.changeState()?.pickupStart;
    return own ? slots.map(slot => slot.start === own ? { ...slot, booked: slot.booked - 1 } : slot) : slots;
  }

  /**
   * Keeps the chosen window when it still has a free place in the menu's `slots` (the API's numbers, R3), else chooses
   * the first window with one, else none.
   */
  keepPickupIn(slots: PickupSlot[]): void {
    const free = this.slotsFor(slots).filter(slot => slot.booked < slot.capacity);
    if (free.some(slot => slot.start === this.pickupState())) return;
    this.pickupState.set(free[0]?.start ?? '');
  }

  /** The order this cart makes for its day: what `POST /api/v1/orders` receives (the API takes the student from the sign-in). */
  toOrder(): PlaceOrderRequest {
    return { menuDate: this.dateState(), ...this.toUpdate() };
  }

  /** The change this cart makes to the order it is changing: what `PUT /api/v1/orders/{id}` receives. */
  toUpdate(): UpdateOrderRequest {
    return {
      pickupStart: this.pickupState(),
      lines: this.itemsState().map(item => ({ menuItemId: item.product.id, quantity: item.quantity }))
    };
  }

  /**
   * Sends the ticket: places a new order, or saves the change to the order being changed. On success the cart is
   * emptied; the answer names the order and whether it was a change, for the page that shows it.
   */
  checkout(): Observable<{ orderId: Guid; changed: boolean }> {
    const change = this.changeState();
    const sent = change ? this.ordersApi.updateOrder(change.orderId, this.toUpdate()) : this.ordersApi.placeOrder(this.toOrder());
    return sent.pipe(map(order => {
      this.clear();
      return { orderId: order.id, changed: !!change };
    }));
  }

  /**
   * Empties the cart, forgets the window and stops changing an order, for the same day (after an order is placed or
   * changed, when a change is discarded, or on sign-out).
   */
  clear(): void {
    this.itemsState.set([]);
    this.pickupState.set('');
    this.changeState.set(null);
  }
}

/** The kept cart, or null when there is none, it cannot be read, or it is not a cart's shape. */
function readSaved(): SavedCart | null {
  try {
    const raw = sessionStorage.getItem(CART_KEY);
    if (!raw) return null;
    const cart = JSON.parse(raw) as Partial<SavedCart> | null;
    if (!cart || !Array.isArray(cart.items) || typeof cart.date !== 'string' || typeof cart.pickup !== 'string') return null;
    return { items: cart.items, date: cart.date, pickup: cart.pickup, change: cart.change ?? null };
  } catch {
    return null;
  }
}
