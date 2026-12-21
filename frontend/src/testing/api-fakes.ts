// Builders for the API's records in specs (frontend-testing skill): valid defaults, override what the test is about.
import {
  Account, AuditEntry, CanteenSettings, DailyMenu, DailyReport, DayOrder, DemandForecast, ForecastAccuracy, ForecastBacktest, MenuDish, MenuEntry, PeriodReport, PickupSlot, PlaceOrderResponse, Product,
  Profile, StaffAccount, StudentAccount, StudentOrder, StudentSpending,
  Takings, Wallet, WalletEntry, WalletMove, NotificationsPage, StudentNotification
} from '../app/core/models/api.models';

let next = 0;
const id = (prefix: string) => `${prefix}-0000-7000-8000-${String(++next).padStart(12, '0')}`;

/** Monday 2 Nov 2026, before the cutoff: the same "today" as the backend's TestClock. */
export function settings(overrides: Partial<CanteenSettings> = {}): CanteenSettings {
  return {
    timeZone: 'Europe/Bucharest', orderCutoffLocal: '10:00:00', today: '2026-11-02', todayOrdersClosed: false, nowLocal: '09:30:00',
    pickupStartLocal: '12:00:00', pickupEndLocal: '15:00:00', pickupWindowMinutes: 15, maxOrdersPerWindow: 20, ...overrides
  };
}

export function product(overrides: Partial<Product> = {}): Product {
  return { id: id('0195d000'), name: 'Tomato soup', category: 'Soup', price: 12.5, isActive: true, description: '', allergens: [], ...overrides };
}

/** A dish of 10 portions; one order may hold 2 of them, the API's default share of 20 % (R29). */
export function dish(overrides: Partial<MenuDish> = {}): MenuDish {
  return { ...product(), portionsLeft: 10, portionsTotal: 10, maxPerOrder: 2, ...overrides };
}

export function entry(menuItemId: string, overrides: Partial<MenuEntry> = {}): MenuEntry {
  return { id: id('0195e000'), menuItemId, portionsTotal: 10, portionsLeft: 10, maxPerOrder: 2, ...overrides };
}

export function slot(start: string, overrides: Partial<PickupSlot> = {}): PickupSlot {
  const [hour, minute] = start.split(':').map(Number);
  const endMinutes = hour * 60 + minute + 15;
  const end = `${String(Math.floor(endMinutes / 60)).padStart(2, '0')}:${String(endMinutes % 60).padStart(2, '0')}:00`;
  return { id: id('0195f000'), start: `${start}:00`, end, capacity: 20, booked: 0, ...overrides };
}

export function menu(date: string, entries: MenuEntry[], slots: PickupSlot[] = [slot('12:00')]): DailyMenu {
  return { id: id('0195a000'), date, entries, slots };
}

export function placedOrder(overrides: Partial<PlaceOrderResponse> = {}): PlaceOrderResponse {
  return {
    id: id('0195b000'), studentId: id('0195c000'), menuDate: '2026-11-03', pickupStart: '12:00:00', lines: [], payment: 'AtCounter', total: 0,
    ...overrides
  };
}

/** An order at the counter: Ana Pop's, placed, one soup in the 12:00 window (SYNTHETIC). */
export function dayOrder(overrides: Partial<DayOrder> = {}): DayOrder {
  return {
    id: id('0195e000'), studentName: 'Ana Pop (SYNTHETIC)', pickupStart: '12:00:00', pickupEnd: '12:15:00', status: 'Placed',
    lines: [{ menuItemId: id('0195d000'), name: 'Tomato soup', quantity: 1, unitPrice: 12.5 }], payment: 'AtCounter', total: 12.5, ...overrides
  };
}

export function studentOrder(overrides: Partial<StudentOrder> = {}): StudentOrder {
  return {
    id: id('0195b000'), menuDate: '2026-11-03', pickupStart: '12:15:00', pickupEnd: '12:30:00', status: 'Placed',
    placedAtUtc: '2026-11-02T07:00:00Z', canRate: false, lines: [{ menuItemId: id('0195d000'), name: 'Tomato soup', quantity: 2, liked: null, unitPrice: 12.5 }],
    payment: 'AtCounter', total: 25, ...overrides
  };
}

export function report(overrides: Partial<DailyReport> = {}): DailyReport {
  return {
    menuId: id('0195a000'), date: '2026-11-02', portionsTotal: 20, portionsOrdered: 3, toCollect: 1, pickedUp: 1, noShow: 1, turnedAway: 0,
    leftover: 17, wasted: 18, noShowValue: 12.5,
    dishes: [{ menuItemId: id('0195d000'), name: 'Tomato soup', portionsTotal: 20, portionsLeft: 17, portionsOrdered: 3, toCollect: 1, pickedUp: 1, noShow: 1, turnedAway: 0,
      leftover: 17, wasted: 18, noShowValue: 12.5 }],
    slots: [], takings: takings(), ...overrides
  };
}

/** A day's or a period's money (D66): no money moved unless the test says so. */
export function takings(overrides: Partial<Takings> = {}): Takings {
  return { takenWallet: 0, takenCounter: 0, refunded: 0, keptFromNoShows: 0, ...overrides };
}

/** The student's wallet (route 43): 20 RON after one top-up, unless the test says otherwise. */
export function wallet(overrides: Partial<Wallet> = {}): Wallet {
  return { balance: 20, entries: [walletEntry()], page: 1, pageSize: 20, totalCount: 1, ...overrides };
}

export function walletEntry(overrides: Partial<WalletEntry> = {}): WalletEntry {
  return { id: id('0196a000'), kind: 'TopUp', amount: 20, createdAtUtc: '2026-11-02T07:15:00Z', orderId: null, menuDate: null, byCard: false, ...overrides };
}

/**
 * The student's spending (route 55, R38) over 1 Jun to 2 Nov 2026, the period the page opens on for `settings()`' today:
 * 100 RON for four orders in three of the six months, every month sent (the empty ones as zeros) and oldest first, the
 * dishes by the money paid, as the API answers.
 */
export function spending(overrides: Partial<StudentSpending> = {}): StudentSpending {
  return {
    from: '2026-06-01', to: '2026-11-02', total: 100, wallet: 62.5, atCounter: 37.5, orders: 4,
    months: [
      { month: '2026-06', total: 0, wallet: 0, atCounter: 0, orders: 0 },
      { month: '2026-07', total: 0, wallet: 0, atCounter: 0, orders: 0 },
      { month: '2026-08', total: 0, wallet: 0, atCounter: 0, orders: 0 },
      { month: '2026-09', total: 25, wallet: 25, atCounter: 0, orders: 1 },
      { month: '2026-10', total: 62.5, wallet: 37.5, atCounter: 25, orders: 2 },
      { month: '2026-11', total: 12.5, wallet: 0, atCounter: 12.5, orders: 1 }
    ],
    topDishes: [
      { menuItemId: id('0195d000'), name: 'Tomato soup', portions: 5, amount: 62.5 },
      { menuItemId: id('0195d000'), name: 'Apple pie', portions: 3, amount: 37.5 }
    ],
    ...overrides
  };
}

/** The counter's answer to a top-up or a payout (routes 44, 45): Ana Pop's wallet (SYNTHETIC). */
export function walletMove(overrides: Partial<WalletMove> = {}): WalletMove {
  return {
    entryId: id('0196a000'), studentId: id('0195c000'), email: 'ana.pop@info.uaic.ro', name: 'Ana Pop (SYNTHETIC)', amount: 20, balance: 20,
    createdAtUtc: '2026-11-02T07:15:00Z', ...overrides
  };
}

/** A period report for Tue 27 Oct to Mon 2 Nov 2026 with two menus (route 30). */
export function periodReport(overrides: Partial<PeriodReport> = {}): PeriodReport {
  return {
    from: '2026-10-27', to: '2026-11-02',
    totals: { daysWithMenu: 2, cooked: 45, ordered: 30, pickedUp: 24, noShow: 2, turnedAway: 3, noShowRate: 0.0769,
      leftover: 15, wasted: 17, wasteRate: 0.3778, noShowValue: 25,
      takings: takings({ takenWallet: 180, takenCounter: 130.5, refunded: 12.5, keptFromNoShows: 25 }) },
    days: [
      { date: '2026-10-30', cooked: 25, ordered: 18, pickedUp: 16, noShow: 2, turnedAway: 3, leftover: 7, wasted: 9, noShowValue: 25, takings: takings({ takenWallet: 120, takenCounter: 90.5, refunded: 12.5, keptFromNoShows: 25 }) },
      { date: '2026-11-02', cooked: 20, ordered: 12, pickedUp: 8, noShow: 0, turnedAway: 0, leftover: 8, wasted: 8, noShowValue: 0, takings: takings({ takenWallet: 60, takenCounter: 40 }) }
    ],
    dishes: [
      { menuItemId: id('0195d000'), name: 'Tomato soup', category: 'Soup', daysOnMenu: 2, cooked: 30, ordered: 21, pickedUp: 17, noShow: 1, turnedAway: 3,
        thumbsUp: 2, ratings: 3, likedShare: 0.6667, leftover: 9, wasted: 10, noShowValue: 12.5 },
      { menuItemId: id('0195d000'), name: 'Apple pie', category: 'Dessert', daysOnMenu: 1, cooked: 15, ordered: 9, pickedUp: 7, noShow: 1, turnedAway: 0,
        thumbsUp: 0, ratings: 0, likedShare: null, leftover: 6, wasted: 7, noShowValue: 12.5 }
    ],
    ...overrides
  };
}

/** A baseline forecast for Tue 3 to Mon 9 Nov 2026 from 20 working days of history (UC-10). */
export function forecast(overrides: Partial<DemandForecast> = {}): DemandForecast {
  return {
    mode: 'baseline', model: 'seasonal-naive', generatedAtUtc: '2026-11-02T07:30:00Z',
    historyFrom: '2026-10-05', historyTo: '2026-10-30', historyDays: 20,
    days: [
      { date: '2026-11-03', portions: 412, lower: 412, upper: 412, dishes: [] },
      { date: '2026-11-04', portions: 398, lower: 398, upper: 398, dishes: [] },
      { date: '2026-11-05', portions: 377, lower: 377, upper: 377, dishes: [] },
      { date: '2026-11-06', portions: 318, lower: 318, upper: 318, dishes: [] },
      { date: '2026-11-09', portions: 455, lower: 455, upper: 455, dishes: [] }
    ],
    dishWeights: [],
    note: 'Suggestion only. Stock is never changed automatically.', ...overrides
  };
}

/** The baseline's accuracy over three days (route 31): it answered, so the forecast equals the baseline (D44). */
export function forecastAccuracy(overrides: Partial<ForecastAccuracy> = {}): ForecastAccuracy {
  return {
    model: 'seasonal-naive',
    forecastMae: 6.333333333333333, forecastMape: 4.275793650793651,
    baselineMae: 6.333333333333333, baselineMape: 4.275793650793651,
    days: [
      { date: '2026-10-28', ordered: 150, forecast: 140, baseline: 140 },
      { date: '2026-10-29', ordered: 160, forecast: 163, baseline: 163 },
      { date: '2026-10-30', ordered: 140, forecast: 146, baseline: 146 }
    ],
    ...overrides
  };
}

/**
 * The forecasters compared over two weeks (route 69, D73): the baseline served and first, then SSA and the median,
 * the errors unrounded as the API sends them.
 */
export function forecastBacktest(overrides: Partial<ForecastBacktest> = {}): ForecastBacktest {
  return {
    served: 'seasonal-naive',
    models: [
      { model: 'seasonal-naive', mae: 24.66 },
      { model: 'ssa-w10-s60-rauto', mae: 36.71 },
      { model: 'seasonal-median-3', mae: 31.24 }
    ],
    weeks: [
      { weekOf: '2026-10-19', days: 5, errors: [{ model: 'seasonal-naive', mae: 20 }, { model: 'ssa-w10-s60-rauto', mae: 30.4 }, { model: 'seasonal-median-3', mae: 25.25 }] },
      { weekOf: '2026-10-26', days: 4, errors: [{ model: 'seasonal-naive', mae: 30 }, { model: 'ssa-w10-s60-rauto', mae: 44 }, { model: 'seasonal-median-3', mae: 38.5 }] }
    ],
    ...overrides
  };
}

/** The body the API sends for an error (RFC 9457 ProblemDetails with our code). */
export function problem(code: string, status: number, detail = `${code} (detail from the API)`) {
  return { body: { type: 'about:blank', title: 'Error', status, detail, code }, init: { status, statusText: 'Error' } };
}

/** A staff account as the administrator sees it (SYNTHETIC); an active manager unless overridden. */
export function staffAccount(overrides: Partial<StaffAccount> = {}): StaffAccount {
  return { id: id('0195f100'), email: 'manager@canteen.example', name: 'Canteen Manager (SYNTHETIC)', role: 'Manager', isActive: true, ...overrides };
}

/** A signed-in account (SYNTHETIC); a student unless the role is given. */
export function account(overrides: Partial<Account> = {}): Account {
  return { id: id('0195f000'), email: 'ana.pop@student.example', name: 'Ana Pop (SYNTHETIC)', role: 'Student', ...overrides };
}

/** The signed-in account's profile (SYNTHETIC, D68): a student with no language chosen and nothing hidden unless overridden. */
export function profile(overrides: Partial<Profile> = {}): Profile {
  return { id: id('0195f000'), email: 'ana.pop@student.example', name: 'Ana Pop (SYNTHETIC)', role: 'Student', language: null, hiddenAllergens: [], emailNotifications: [], ...overrides };
}

/** A student as the administrator sees it (SYNTHETIC); active unless overridden. */
export function studentAccount(overrides: Partial<StudentAccount> = {}): StudentAccount {
  return { id: id('0195f200'), email: 'ana.pop@info.uaic.ro', name: 'Ana Pop (SYNTHETIC)', isActive: true, ...overrides };
}

/** A staff action (R45): the manager added Tomato soup (SYNTHETIC) at 12.50 RON on Mon 2 Nov at 09:15, unless overridden. */
export function auditEntry(overrides: Partial<AuditEntry> = {}): AuditEntry {
  return {
    id: id('0195a0d1'), atUtc: '2026-11-02T07:15:00Z',
    actor: { id: id('0195a0d2'), name: 'Maria Manager (SYNTHETIC)', email: 'manager@canteen.example' },
    action: 'DishCreated', target: { id: id('0195a0d3'), label: 'Tomato soup (SYNTHETIC)', email: null },
    amount: 12.5, previousAmount: null, role: null, isActive: null, ...overrides
  };
}

/** A notification (D70): a dish back for Tue 3 Nov, unread, unless overridden. */
export function notification(overrides: Partial<StudentNotification> = {}): StudentNotification {
  return {
    id: id('0197a000'), kind: 'DishBack', createdAtUtc: '2026-11-02T07:40:00Z', isRead: false,
    menuDate: '2026-11-03', menuItemId: id('0193b000'), dishName: 'Tomato soup', orderId: null, amount: null, ...overrides
  };
}

/** One page of notifications (route 56): one unread dish back unless overridden. */
export function notificationsPage(overrides: Partial<NotificationsPage> = {}): NotificationsPage {
  return { items: [notification()], page: 1, pageSize: 20, totalCount: 1, unreadCount: 1, ...overrides };
}
