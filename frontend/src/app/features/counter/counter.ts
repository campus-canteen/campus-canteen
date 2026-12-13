import { DayOrder, IsoTime } from '../../core/models/api.models';
import { secondsOfDay } from '../../core/time/canteen-time';

/** Where a pickup window stands at the canteen's time now: the one being served, one still to come, or one over. */
export type WindowState = 'now' | 'next' | 'ended';

/** A pickup window at the counter with its orders (in the API's order: by the student's name) and what is left to hand out. */
export interface CounterWindow {
  start: IsoTime;
  end: IsoTime;
  state: WindowState;
  orders: DayOrder[];
  toCollect: number;
}

/**
 * The day's pickup windows for the counter: every window of the menu, and any other an order names, each with its
 * orders; an ended window without orders is left out, since nothing in it is left to do. The window being served comes
 * first, then those still to come, then the ended ones, each part in time order.
 * Before the API's time is known (`now` null) every window is still to come. A hint only: the API decides (R6, R7).
 */
export function counterWindows(slots: { start: IsoTime; end: IsoTime }[], orders: DayOrder[], now: number | null): CounterWindow[] {
  const windows = new Map<IsoTime, { start: IsoTime; end: IsoTime }>();
  for (const slot of slots) windows.set(slot.start, { start: slot.start, end: slot.end });
  for (const order of orders) if (!windows.has(order.pickupStart)) windows.set(order.pickupStart, { start: order.pickupStart, end: order.pickupEnd });

  const rank: Record<WindowState, number> = { now: 0, next: 1, ended: 2 };
  return [...windows.values()]
    .map(window => {
      const own = orders.filter(order => order.pickupStart === window.start);
      return { ...window, state: windowState(window, now), orders: own, toCollect: own.filter(order => order.status === 'Placed').length };
    })
    .filter(window => window.state !== 'ended' || window.orders.length > 0)
    .sort((a, b) => rank[a.state] - rank[b.state] || secondsOfDay(a.start) - secondsOfDay(b.start));
}

/** Whether the window has ended, holds `now`, or is still to come; still to come while `now` is unknown. */
export function windowState(window: { start: IsoTime; end: IsoTime }, now: number | null): WindowState {
  if (now === null || now < secondsOfDay(window.start)) return 'next';
  return now < secondsOfDay(window.end) ? 'now' : 'ended';
}

/** True when the student's name holds the search, ignoring case and diacritics ("stefan" finds "Ștefan"). */
export function matchesStudent(order: DayOrder, search: string): boolean {
  const wanted = fold(search.trim());
  return !wanted || fold(order.studentName ?? '').includes(wanted);
}

function fold(text: string): string {
  return text.normalize('NFD').replace(/\p{M}/gu, '').toLocaleLowerCase('en');
}

/** The status in the counter's words. */
export const STATUS_LABEL: Record<DayOrder['status'], string> = {
  Placed: $localize`:@@counter.status.placed:To collect`,
  PickedUp: $localize`:@@orders.status.pickedUp:Picked up`,
  NoShow: $localize`:@@orders.status.noShow:No-show`,
  Cancelled: $localize`:@@orders.status.cancelled:Cancelled`
};

/** A student the API could not name (an account removed since). */
export const UNKNOWN_STUDENT = $localize`:@@counter.unknownStudent:Unknown student`;

/** A dish the API could not name (deleted since the order). */
export const UNKNOWN_DISH = $localize`:@@counter.unknownDish:A dish no longer on the list`;

/**
 * How the order's money stands at the counter (R32, D66): a wallet order is paid already; an order paid at the counter
 * is to be paid while it waits, paid once picked up, and never paid when missed.
 */
export function paymentLabel(order: DayOrder): string {
  if (order.payment === 'Wallet') return $localize`:@@counter.pay.wallet:Paid from wallet`;
  switch (order.status) {
    case 'Placed': return $localize`:@@counter.pay.toPay:Pay at counter`;
    case 'PickedUp': return $localize`:@@counter.pay.paid:Paid in cash`;
    default: return $localize`:@@counter.pay.notPaid:Not paid`;
  }
}

/** True while the counter still takes the order's money in cash: paid at the counter and not yet handed out. */
export function takesCash(order: DayOrder): boolean {
  return order.payment === 'AtCounter' && order.status === 'Placed';
}
