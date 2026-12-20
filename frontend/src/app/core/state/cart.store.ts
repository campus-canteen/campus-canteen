import { DestroyRef, Injectable, computed, effect, inject, signal } from '@angular/core';
import { BehaviorSubject, Observable, catchError, filter, map, take } from 'rxjs';
import { CartsApiService } from '../api/carts-api.service';
import { OrdersApiService } from '../api/orders-api.service';
import { problemMessage } from '../api/api-error';
import { activeLanguage } from './language.store';
import {
  CartItem, Guid, IsoDate, IsoTime, MenuDish, PaymentMethod, PickupSlot, PlaceOrderRequest, SaveCartRequest, StudentOrder,
  UpdateOrderRequest
} from '../models/api.models';

/** Where this tab keeps the cart's day and a change of a placed order in progress (D57, D60): `sessionStorage`. */
export const CART_KEY = 'cc.cart';

/** How long after the student's last change the cart is saved (D60: about half a second). */
export const CART_SAVE_DELAY_MS = 500;

/** What the tab keeps: the day, and the whole cart only while it changes a placed order. */
interface SavedCart {
  items: CartItem[];
  date: IsoDate;
  pickup: IsoTime | '';
  change: OrderChange | null;
}

/**
 * The placed order the cart is changing (R20): what it held when the change started, each line at its own price, how
 * it is paid and its total (R32). A change kept by a tab from before payments has no price, method or total: the dish's
 * price, `AtCounter` and the cart's total stand in.
 */
export interface OrderChange {
  orderId: Guid;
  pickupStart: IsoTime;
  lines: { menuItemId: Guid; quantity: number; unitPrice?: number }[];
  payment?: PaymentMethod;
  total?: number;
}

/**
 * What `orderAgain` did with a past order's dishes: how many of its dishes are now on the ticket, the names of those
 * left out (not on the day's menu, or none left) and of those added with fewer portions than the order had (the
 * portions left, or one order's share, R29).
 */
export interface OrderAgainResult {
  added: number;
  missing: string[];
  fewer: string[];
}

/**
 * The student's cart for one menu day, with the pickup window chosen for it. It never holds more of a dish than the
 * portions left (R4). It lives at the root, so it survives moving between pages (the menu, the ticket).
 *
 * A cart for a new order is the API's (D60, R28): `forDate` reads the day's cart (route 35) and every change the student
 * makes is saved whole (route 36) `CART_SAVE_DELAY_MS` after the last one, one save at a time, so it is found again after
 * signing out or on another device. A failed load or save says so (`syncError`) and the cart stays as it is here.
 * While it changes a placed order (`startChange`, R20), nothing is saved to the API: the change is kept in this tab's
 * `sessionStorage` (so a reload, the language switch, D57, keeps it), and the order's own portions and its place in its
 * window count as available, since the order gives them back when it changes; the API decides.
 * Signing out (`reset`) empties the cart here, never on the API.
 */
@Injectable({ providedIn: 'root' })
export class CartStore {
  private readonly ordersApi = inject(OrdersApiService);
  private readonly cartsApi = inject(CartsApiService);
  private readonly saved = readSaved();
  private readonly itemsState = signal<CartItem[]>(this.saved?.items ?? []);
  private readonly dateState = signal<IsoDate>(this.saved?.date ?? '');
  private readonly pickupState = signal<IsoTime | ''>(this.saved?.pickup ?? '');
  private readonly changeState = signal<OrderChange | null>(this.saved?.change ?? null);
  private readonly paymentState = signal<PaymentMethod>('AtCounter');
  private readonly syncErrorState = signal('');
  private readonly saidState = signal('');
  /** The day whose saved cart was asked for since the app started or the student signed out. */
  private fetchedDate: IsoDate = '';
  /** Counts the student's own changes, so a load answering after one does not undo it. */
  private edits = 0;
  private timer: ReturnType<typeof setTimeout> | undefined;
  /** The save waiting for its delay to pass. */
  private pending: SaveCartRequest | null = null;
  private sending = false;
  /** True while no save is on its way or waiting for one, for `saveNow`. */
  private readonly idle = new BehaviorSubject(true);
  /** The day whose saved cart has answered (or failed to), for `orderAgain`; empty while none has. */
  private readonly loadedDate = new BehaviorSubject<IsoDate>('');
  /** The save waiting for the one being sent to answer. */
  private queued: SaveCartRequest | null = null;

  readonly items = this.itemsState.asReadonly();
  /** The chosen pickup window's start; empty when none is chosen. */
  readonly pickupStart = this.pickupState.asReadonly();
  /** The menu day the cart is for; empty before a day is chosen. */
  readonly date = this.dateState.asReadonly();
  /** The placed order being changed, or null when the cart makes a new order. */
  readonly changing = this.changeState.asReadonly();
  /** Why the cart could not be loaded from or saved to the API; empty when it could. */
  readonly syncError = this.syncErrorState.asReadonly();
  /**
   * The student's last change to the dishes, as a sentence ("Tomato soup: 2 on your ticket."), for the shell's live
   * region: a screen reader hears what *Add to cart*, + or − did, which the eye reads off the ticket. Empty after
   * anything else empties or replaces the cart (an order placed, another day, signing out).
   */
  readonly said = this.saidState.asReadonly();
  readonly count = computed(() => this.itemsState().reduce((sum, item) => sum + item.quantity, 0));
  /** The ticket's total in RON, each line at `priceOf` (R32), rounded to the cent. */
  readonly total = computed(() => roundCents(this.itemsState().reduce((sum, item) => sum + this.priceOf(item) * item.quantity, 0)));
  /**
   * How the order is paid (R32): the student's choice for a new order (`AtCounter` until they choose), the order's own
   * method while it is changed, since it never changes.
   */
  readonly payment = computed<PaymentMethod>(() => {
    const change = this.changeState();
    return change ? change.payment ?? 'AtCounter' : this.paymentState();
  });
  /**
   * What saving the ticket takes from the wallet in RON: a new order's total, or a change's difference (negative when it
   * gives money back, R33). Only a hint: the API charges it.
   */
  readonly due = computed(() => {
    const change = this.changeState();
    return change ? roundCents(this.total() - (change.total ?? this.total())) : this.total();
  });

  constructor() {
    effect(() => {
      const date = this.dateState();
      const change = this.changeState();
      const cart: SavedCart = change
        ? { items: this.itemsState(), date, pickup: this.pickupState(), change }
        : { items: [], date, pickup: '', change: null };
      try {
        if (!date && !change) sessionStorage.removeItem(CART_KEY);
        else sessionStorage.setItem(CART_KEY, JSON.stringify(cart));
      } catch { /* storage unavailable or full: the day and a change last until the page reloads */ }
    });
    inject(DestroyRef).onDestroy(() => clearTimeout(this.timer));
  }

  /** A line's price: a dish kept from the order being changed keeps the order's price (R32), any other its price now. */
  priceOf(item: CartItem): number {
    return this.changeState()?.lines.find(line => line.menuItemId === item.product.id)?.unitPrice ?? item.product.price;
  }

  /** The student chooses how a new order is paid (R32); a change keeps the order's own method, so it is ignored then. */
  choosePayment(method: PaymentMethod): void {
    if (!this.changeState()) this.paymentState.set(method);
  }

  quantityOf(dishId: string): number {
    return this.itemsState().find(item => item.product.id === dishId)?.quantity ?? 0;
  }

  /** The portions of `dishId` the order being changed already holds: they are the student's to keep. */
  ownPortions(dishId: string): number {
    return this.changeState()?.lines.find(line => line.menuItemId === dishId)?.quantity ?? 0;
  }

  /**
   * The most of `dish` this cart may hold: the portions left (with those the order being changed holds) and never more
   * than one order's share (R29, the API's `maxPerOrder`).
   */
  limitOf(dish: MenuDish): number {
    return Math.min(dish.maxPerOrder, dish.portionsLeft + this.ownPortions(dish.id));
  }

  canAdd(dish: MenuDish): boolean {
    return this.quantityOf(dish.id) < this.limitOf(dish);
  }

  /** True when the share of one order (R29), not the portions left, is what stops another portion of `dish`. */
  atShare(dish: MenuDish): boolean {
    return this.quantityOf(dish.id) >= dish.maxPerOrder && dish.maxPerOrder < dish.portionsLeft + this.ownPortions(dish.id);
  }

  add(dish: MenuDish): void {
    if (!this.canAdd(dish)) return;
    this.itemsState.update(items => {
      const current = items.find(item => item.product.id === dish.id);
      return current
        ? items.map(item => item.product.id === dish.id ? { ...item, quantity: item.quantity + 1 } : item)
        : [...items, { product: dish, quantity: 1 }];
    });
    this.say(dish.name, this.quantityOf(dish.id));
    this.changed();
  }

  decrement(dishId: string): void {
    const name = this.itemsState().find(item => item.product.id === dishId)?.product.name;
    this.itemsState.update(items => items
      .map(item => item.product.id === dishId ? { ...item, quantity: item.quantity - 1 } : item)
      .filter(item => item.quantity > 0));
    if (name !== undefined) this.say(name, this.quantityOf(dishId));
    this.changed();
  }

  /** What `add` or `decrement` just did, in words; the count in it makes each message differ from the one before. */
  private say(name: string, quantity: number): void {
    this.saidState.set(quantity
      ? $localize`:@@cart.said.count:${name}:dish:: ${quantity}:count: on your ticket.`
      : $localize`:@@cart.said.removed:${name}:dish:: off your ticket.`);
  }

  /**
   * Makes the cart the one for `date`: the same day keeps its dishes and window; another day (or the same day the first
   * time since the app started or the student signed in) starts empty, stops changing an order (which stays as it was)
   * and loads the day's saved cart (route 35). Its lines are matched to `dishes`, the day's menu: a dish no longer on it
   * is left out. Its window replaces the one chosen meanwhile, if it has one, and is then kept in `slots`, the day's
   * windows, as `keepPickupIn` does. A change still waiting to be saved for the day before is sent first.
   */
  forDate(date: IsoDate, dishes: MenuDish[], slots: PickupSlot[] = []): void {
    if (date === this.dateState() && (this.changeState() || this.fetchedDate === date)) return;
    this.sendPending();
    this.dateState.set(date);
    this.itemsState.set([]);
    this.pickupState.set('');
    this.changeState.set(null);
    this.syncErrorState.set('');
    this.saidState.set('');
    this.fetchedDate = date;
    this.loadedDate.next('');
    if (!date) return;

    const edits = this.edits;
    const answered = () => this.dateState() === date && this.edits === edits && !this.changeState();
    const loaded = () => { if (this.dateState() === date) this.loadedDate.next(date); };
    this.cartsApi.getCart(date).subscribe({
      // The saved cart first, then `loaded` (what `orderAgain` waits for), so the order's dishes join it, never replace it.
      next: cart => {
        if (answered()) {
          this.itemsState.set(cart.lines.flatMap(line => {
            const dish = dishes.find(candidate => candidate.id === line.menuItemId);
            return dish ? [{ product: dish, quantity: line.quantity }] : [];
          }));
          if (cart.pickupStart) this.pickupState.set(cart.pickupStart);
          if (slots.length) this.keepPickupIn(slots);
        }
        loaded();
      },
      error: (error: unknown) => {
        if (answered()) this.syncErrorState.set(problemMessage(error, $localize`:@@cart.loadFailed:Your saved ticket for this day could not be loaded, so it starts empty here. Reload the page to try again.`));
        loaded();
      }
    });
  }

  /**
   * Puts the dishes of a past `order` on the ticket of the cart's day (*Order again*), once that day's saved cart has
   * loaded, so nothing already on it is lost: each dish gets the larger of its quantity there and the order's, never
   * more than `limitOf` (the API's numbers). A dish not among `dishes` (the day's menu) or with no portion left is left
   * out. Saved like any change (route 36); the API decides when the order is placed (R4, R11, R29).
   */
  orderAgain(order: StudentOrder, dishes: MenuDish[]): Observable<OrderAgainResult> {
    const date = this.dateState();
    return this.loadedDate.pipe(
      filter(loaded => !!date && loaded === date && this.dateState() === date),
      take(1),
      map(() => this.fillAgain(order, dishes))
    );
  }

  private fillAgain(order: StudentOrder, dishes: MenuDish[]): OrderAgainResult {
    const missing: string[] = [];
    const fewer: string[] = [];
    let items = this.itemsState();
    for (const line of order.lines) {
      const dish = dishes.find(candidate => candidate.id === line.menuItemId);
      const name = dish?.name ?? line.name ?? $localize`:@@order.menuItem:Menu item`;
      const limit = dish ? this.limitOf(dish) : 0;
      const current = items.find(item => item.product.id === dish?.id)?.quantity ?? 0;
      // A dish already on the ticket stays on it, even with none left now: it is not left out, only perhaps fewer.
      if (!dish || (limit <= 0 && !current)) {
        missing.push(name);
        continue;
      }
      const quantity = Math.max(current, Math.min(line.quantity, limit));
      if (quantity < line.quantity) fewer.push(name);
      items = current
        ? items.map(item => item.product.id === dish.id ? { ...item, quantity } : item)
        : [...items, { product: dish, quantity }];
    }
    const added = order.lines.length - missing.length;
    if (added) {
      this.itemsState.set(items);
      this.saidState.set('');
      this.changed();
    }
    return { added, missing, fewer };
  }

  /**
   * Starts changing `order` (R20): its day, its dishes as they are on the menu (`dishes`, the API's numbers) and its
   * window. A dish no longer among `dishes` (deactivated since) is left out, and saving would drop it from the order:
   * the answer is how many lines were left out, so the page can say so.
   */
  startChange(order: StudentOrder, dishes: MenuDish[]): number {
    this.cancelPending();
    this.dateState.set(order.menuDate);
    this.pickupState.set(order.pickupStart);
    this.syncErrorState.set('');
    this.changeState.set({
      orderId: order.id,
      pickupStart: order.pickupStart,
      lines: order.lines.map(line => ({ menuItemId: line.menuItemId, quantity: line.quantity, unitPrice: line.unitPrice })),
      payment: order.payment,
      total: order.total
    });
    const items = order.lines.flatMap(line => {
      const dish = dishes.find(candidate => candidate.id === line.menuItemId);
      return dish ? [{ product: dish, quantity: line.quantity }] : [];
    });
    this.itemsState.set(items);
    return order.lines.length - items.length;
  }

  /** The student chooses a window: saved like a dish. */
  choosePickup(start: IsoTime): void {
    this.pickupState.set(start);
    this.changed();
  }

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
   * the first window with one, else none. Not saved by itself: the student's next change saves it.
   */
  keepPickupIn(slots: PickupSlot[]): void {
    const free = this.slotsFor(slots).filter(slot => slot.booked < slot.capacity);
    if (free.some(slot => slot.start === this.pickupState())) return;
    this.pickupState.set(free[0]?.start ?? '');
  }

  /** The order this cart makes for its day: what `POST /api/v1/orders` receives (the API takes the student from the sign-in). */
  toOrder(): PlaceOrderRequest {
    return { menuDate: this.dateState(), ...this.toUpdate(), language: activeLanguage(), payment: this.paymentState() };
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
   * emptied (placing the order deleted the saved cart, R28); the answer names the order and whether it was a change,
   * for the page that shows it. A save still waiting, for its delay or behind the one on its way, is not sent, since the
   * order carries the whole cart and a save after it would store the cart again (Sprint 7 review, finding 3); if the
   * order is refused, the cart is saved again.
   */
  checkout(): Observable<{ orderId: Guid; changed: boolean }> {
    const change = this.changeState();
    const waiting = this.cancelPending();
    const queued = this.queued;
    this.queued = null;
    const unsaved = waiting ?? queued;
    const sent = change ? this.ordersApi.updateOrder(change.orderId, this.toUpdate()) : this.ordersApi.placeOrder(this.toOrder());
    return sent.pipe(
      map(order => {
        this.clear();
        return { orderId: order.id, changed: !!change };
      }),
      catchError((error: unknown) => {
        if (unsaved) this.send(this.toSave());
        throw error;
      })
    );
  }

  /**
   * Empties the cart, forgets the window and stops changing an order, for the same day (after an order is placed or
   * changed, or when a change is discarded). Nothing is sent: the API's cart was deleted with the order, or never held
   * the change.
   */
  clear(): void {
    this.cancelPending();
    this.itemsState.set([]);
    this.pickupState.set('');
    this.changeState.set(null);
    this.paymentState.set('AtCounter');
    this.syncErrorState.set('');
    this.saidState.set('');
  }

  /**
   * Sends at once a save still waiting for its delay and answers once no save is on its way, for signing out (the
   * sign-in a save needs is about to end) and the language switch (its reload would cancel a save on its way). It never
   * fails: a refused save says so as usual and leaves the API's cart as it was.
   */
  saveNow(): Observable<void> {
    this.sendPending();
    return this.idle.pipe(filter(Boolean), take(1), map(() => undefined));
  }

  /** Signing out, or the sign-in ended: the cart is forgotten here, day included; the API keeps it (D60). */
  reset(): void {
    this.clear();
    this.dateState.set('');
    this.fetchedDate = '';
    this.loadedDate.next('');
  }

  /** The student changed the cart: a new order's cart is saved after the delay; a change of an order is not saved. */
  private changed(): void {
    this.edits++;
    if (this.changeState() || !this.dateState()) return;
    this.cancelPending();
    this.pending = this.toSave();
    this.timer = setTimeout(() => this.sendPending(), CART_SAVE_DELAY_MS);
  }

  /** The whole cart as route 36 takes it; with no dish it holds no window either, so the API deletes it. */
  private toSave(): SaveCartRequest {
    const lines = this.toUpdate().lines;
    return { date: this.dateState(), pickupStart: lines.length ? this.pickupState() || null : null, lines };
  }

  private sendPending(): void {
    const request = this.cancelPending();
    if (request) this.send(request);
  }

  /** Stops the waiting save and returns it (null when none was waiting). */
  private cancelPending(): SaveCartRequest | null {
    clearTimeout(this.timer);
    this.timer = undefined;
    const request = this.pending;
    this.pending = null;
    return request;
  }

  /** One save at a time, so the API's last save is the student's last change; a newer one waits for the answer. */
  private send(request: SaveCartRequest): void {
    if (this.sending) {
      this.queued = request;
      return;
    }

    this.sending = true;
    this.idle.next(false);
    const done = () => {
      this.sending = false;
      const next = this.queued;
      this.queued = null;
      if (next) this.send(next);
      else this.idle.next(true);
    };
    this.cartsApi.saveCart(request).subscribe({
      next: () => {
        if (request.date === this.dateState()) this.syncErrorState.set('');
        done();
      },
      error: (error: unknown) => {
        if (request.date === this.dateState()) {
          this.syncErrorState.set(problemMessage(error, $localize`:@@cart.saveFailed:Your ticket could not be saved, so it is only on this device for now. Your next change tries again.`));
        }
        done();
      }
    });
  }
}

/** An amount in RON to the cent, so sums of prices such as 0.1 + 0.2 compare as the API's decimals do. */
export function roundCents(amount: number): number {
  return Math.round(amount * 100) / 100;
}

/** The kept day and change, or null when there is none, it cannot be read, or it is not a cart's shape. */
function readSaved(): SavedCart | null {
  try {
    const raw = sessionStorage.getItem(CART_KEY);
    if (!raw) return null;
    const cart = JSON.parse(raw) as Partial<SavedCart> | null;
    if (!cart || !Array.isArray(cart.items) || typeof cart.date !== 'string' || typeof cart.pickup !== 'string') return null;
    return cart.change
      ? { items: cart.items, date: cart.date, pickup: cart.pickup, change: cart.change }
      : { items: [], date: cart.date, pickup: '', change: null };
  } catch {
    return null;
  }
}
