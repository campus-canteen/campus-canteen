export type Guid = string;
export type IsoDate = string;
export type IsoTime = string;
export type OrderStatus = 'Placed' | 'Cancelled' | 'PickedUp' | 'NoShow';
/** How an order is paid (R32, D66): from the student's prepaid wallet when placed, or in cash at pickup. It never changes. */
export type PaymentMethod = 'Wallet' | 'AtCounter';

export interface CanteenSettings {
  timeZone: string;
  orderCutoffLocal: IsoTime;
  today: IsoDate;
  todayOrdersClosed: boolean;
  /** The canteen-local time when the API answered, to the second: what the cutoff countdown starts from (D31). */
  nowLocal: IsoTime;
  /** The default pickup hours, window length and window capacity for a new menu (D3). */
  pickupStartLocal: IsoTime;
  pickupEndLocal: IsoTime;
  pickupWindowMinutes: number;
  maxOrdersPerWindow: number;
}

/** The EU's 14 allergens (D49, R22), in the API's order: the only values a dish's `allergens` hold. */
export const ALLERGENS = ['Gluten', 'Crustaceans', 'Eggs', 'Fish', 'Peanuts', 'Soybeans', 'Milk', 'Nuts', 'Celery', 'Mustard', 'Sesame',
  'Sulphites', 'Lupin', 'Molluscs'] as const;
export type Allergen = typeof ALLERGENS[number];

export interface Product {
  id: Guid;
  name: string;
  category: string;
  price: number;
  isActive: boolean;
  /** What the dish is (R21); `""` when the manager wrote none. */
  description: string;
  /** The allergens the manager entered (R22), in the list's order; `[]` when none were entered, which never means none. */
  allergens: Allergen[];
}

export interface MenuItemsResponse { items: Product[]; }
/** `POST /api/v1/menu-items`. */
export interface CreateMenuItemRequest { name: string; category: string; price: number; description: string; allergens: Allergen[]; }
/**
 * `PUT /api/v1/menu-items/{id}`: name, category and price are always sent; `isActive`, `description` and `allergens`
 * omitted keep the dish's own (`""` and `[]` clear them).
 */
export interface UpdateMenuItemRequest {
  name: string; category: string; price: number; isActive?: boolean; description?: string; allergens?: Allergen[];
}
export interface MenuEntry {
  id: Guid;
  menuItemId: Guid;
  portionsTotal: number;
  portionsLeft: number;
  /** The most portions of this dish one order may hold (R29, D61), computed by the API. */
  maxPerOrder: number;
}
export interface PickupSlot {
  id: Guid;
  start: IsoTime;
  end: IsoTime;
  capacity: number;
  booked: number;
}
export interface DailyMenu {
  id: Guid;
  date: IsoDate;
  entries: MenuEntry[];
  slots: PickupSlot[];
}
export interface DailyMenusResponse { items: DailyMenu[]; }
export interface PublishDailyMenuRequest {
  date: IsoDate;
  entries: { menuItemId: Guid; portionsTotal: number }[];
  slots: { start: IsoTime; end: IsoTime; capacity: number }[];
}
/** The full new lists of a published menu (`PUT /api/v1/daily-menus/{id}`); dishes and slots kept keep their orders. */
export interface UpdateDailyMenuRequest {
  entries: { menuItemId: Guid; portionsTotal: number }[];
  slots: { start: IsoTime; end: IsoTime; capacity: number }[];
}
/** A dish on the chosen day's menu, with the portions still left out of those cooked (R4) and the most one order may hold (R29). */
export interface MenuDish extends Product { portionsLeft: number; portionsTotal: number; maxPerOrder: number; }
export interface CartItem { product: MenuDish; quantity: number; }
/** The student is the signed-in account (D42), never part of the body. `language` is the UI's (D57): the confirmation email is written in it (D63). */
export interface PlaceOrderRequest {
  menuDate: IsoDate;
  pickupStart: IsoTime;
  lines: { menuItemId: Guid; quantity: number }[];
  language?: 'ro' | 'en' | 'fr';
  /** R32: none is `AtCounter`; a `Wallet` order is charged its total when placed (R33). */
  payment?: PaymentMethod;
}
export interface PlaceOrderResponse {
  id: Guid;
  studentId: Guid;
  menuDate: IsoDate;
  pickupStart: IsoTime;
  /** Each line at its own price (R32): the dish's price when it was put on the order. */
  lines: { menuItemId: Guid; quantity: number; unitPrice: number }[];
  payment: PaymentMethod;
  total: number;
}
/** `PUT /api/v1/orders/{id}` (R20): the window and the full new list of dishes; the date never changes. */
export interface UpdateOrderRequest {
  pickupStart: IsoTime;
  lines: { menuItemId: Guid; quantity: number }[];
}
/** The order after the change, in `PlaceOrder`'s shape. */
export type UpdateOrderResponse = PlaceOrderResponse;
/** One dish of a saved cart (D60): the dish and how many. */
export interface CartLine { menuItemId: Guid; quantity: number; }
/**
 * `GET /api/v1/cart?date=` (route 35, `GetCartResponse`): the signed-in student's cart of a menu day as saved, dishes since
 * taken off the menu included; no cart, or a day whose orders have closed, is no window and no lines.
 */
export interface CartResponse { date: IsoDate; pickupStart: IsoTime | null; lines: CartLine[]; }
/** `PUT /api/v1/cart` (route 36, `SaveCartRequest`): the whole cart of a day; no lines and no window deletes it (R28). */
export type SaveCartRequest = CartResponse;
export interface StudentOrder {
  id: Guid;
  menuDate: IsoDate;
  pickupStart: IsoTime;
  pickupEnd: IsoTime;
  status: OrderStatus;
  placedAtUtc: string;
  /** Whether its dishes can be rated today (R31: picked up, until 7 days after its day), by the API's clock. */
  canRate: boolean;
  /** `liked`: the student's rating of the dish (R31), thumbs up `true`, down `false`, none `null`; `unitPrice` the line's own (R32). */
  lines: { menuItemId: Guid; name: string | null; quantity: number; liked: boolean | null; unitPrice: number }[];
  payment: PaymentMethod;
  /** The lines at their own prices, in RON (R32). */
  total: number;
}

/** One dish's rating for route 42 (R31, D65). */
export interface DishRatingRequest {
  menuItemId: Guid;
  liked: boolean;
}
/** One order of the day at the counter (`GET /api/v1/orders?date=`, UC-19); the name is null only if the account is gone. */
export interface DayOrder {
  id: Guid;
  studentName: string | null;
  pickupStart: IsoTime;
  pickupEnd: IsoTime;
  status: OrderStatus;
  lines: { menuItemId: Guid; name: string | null; quantity: number; unitPrice: number }[];
  /** `AtCounter`: the counter takes `total` in cash at pickup; `Wallet`: already paid (R32). */
  payment: PaymentMethod;
  total: number;
}
/** Every order of the date but the cancelled ones, by pickup start, then the student's name. */
export interface DayOrdersResponse { date: IsoDate; items: DayOrder[]; }
export interface StudentOrdersResponse {
  items: StudentOrder[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface DailyReport {
  menuId: Guid;
  date: IsoDate;
  portionsTotal: number;
  portionsOrdered: number;
  toCollect: number;
  pickedUp: number;
  noShow: number;
  /** Portions sold-out refusals asked for (R19, D47): demand the day could not serve. */
  turnedAway: number;
  /** Sprint 9 item 2: portions cooked that no order took (never below 0). */
  leftover: number;
  /** The leftover and the no-shows' portions: cooked and not eaten. */
  wasted: number;
  /** What the no-shows' portions were ordered at, in RON (each line at its ordering-time price, R32). */
  noShowValue: number;
  dishes: DailyReportDish[];
  slots: DailyReportSlot[];
  /** The day's money in RON (D66); top-ups and payouts are not takings (R34). */
  takings: Takings;
}

/**
 * A day's money, or a period's summed, in RON (routes 17 and 30, D66): `takenWallet` what wallet orders not cancelled still
 * hold, `takenCounter` the totals of `AtCounter` orders picked up, `refunded` every refund to a wallet, `keptFromNoShows`
 * the part of `takenWallet` from no-shows.
 */
export interface Takings {
  takenWallet: number;
  takenCounter: number;
  refunded: number;
  keptFromNoShows: number;
}

export interface DailyReportDish {
  menuItemId: Guid;
  name: string | null;
  portionsTotal: number;
  portionsLeft: number;
  portionsOrdered: number;
  toCollect: number;
  pickedUp: number;
  noShow: number;
  turnedAway: number;
  /** Sprint 9 item 2: portions cooked that no order took (never below 0). */
  leftover: number;
  /** The leftover and the no-shows' portions: cooked and not eaten. */
  wasted: number;
  /** What the no-shows' portions were ordered at, in RON (each line at its ordering-time price, R32). */
  noShowValue: number;
}

export interface DailyReportSlot {
  start: IsoTime;
  end: IsoTime;
  capacity: number;
  booked: number;
}

/** `GET /api/v1/reports/period?from=&to=` (route 30): the day reports of a period added up, both dates included. */
export interface PeriodReport {
  from: IsoDate;
  to: IsoDate;
  totals: PeriodReportTotals;
  /** Only the days with a menu, oldest first. */
  days: PeriodReportDay[];
  /** Every dish on a menu in the period, by name. */
  dishes: PeriodReportDish[];
}

export interface PeriodReportTotals {
  daysWithMenu: number;
  cooked: number;
  ordered: number;
  pickedUp: number;
  noShow: number;
  turnedAway: number;
  /** No-shows of the orders picked up or missed, 0 to 1, rounded to 4 decimals by the API. */
  noShowRate: number;
  /** Sprint 9 item 2: portions cooked that no order took (never below 0). */
  leftover: number;
  /** The leftover and the no-shows' portions: cooked and not eaten. */
  wasted: number;
  /** What the no-shows' portions were ordered at, in RON (each line at its ordering-time price, R32). */
  noShowValue: number;
  /** Wasted over cooked, 0 to 1, rounded to 4 decimals by the API; 0 when nothing was cooked. */
  wasteRate: number;
  /** The days' takings summed (D66). */
  takings: Takings;
}

export interface PeriodReportDay {
  date: IsoDate;
  cooked: number;
  ordered: number;
  pickedUp: number;
  noShow: number;
  turnedAway: number;
  /** Sprint 9 item 2: portions cooked that no order took (never below 0). */
  leftover: number;
  /** The leftover and the no-shows' portions: cooked and not eaten. */
  wasted: number;
  /** What the no-shows' portions were ordered at, in RON (each line at its ordering-time price, R32). */
  noShowValue: number;
  takings: Takings;
}

export interface PeriodReportDish {
  menuItemId: Guid;
  name: string | null;
  category: string | null;
  daysOnMenu: number;
  cooked: number;
  ordered: number;
  pickedUp: number;
  noShow: number;
  turnedAway: number;
  /** R31: the students' thumbs up on orders of the period's days, of `ratings` in all. */
  thumbsUp: number;
  ratings: number;
  /** The share of thumbs up (0 to 1, 4 decimals), `null` with no rating: shown as a dash, never 0 %. */
  likedShare: number | null;
  /** Sprint 9 item 2: portions cooked that no order took (never below 0). */
  leftover: number;
  /** The leftover and the no-shows' portions: cooked and not eaten. */
  wasted: number;
  /** What the no-shows' portions were ordered at, in RON (each line at its ordering-time price, R32). */
  noShowValue: number;
}

/** A wallet entry's kind (R33): top-ups and refunds bring money in, charges and payouts take it out. */
export type WalletEntryKind = 'TopUp' | 'Charge' | 'Refund' | 'Payout';
/** One move of the student's wallet; `amount` is signed (money in positive); the order and its day only for a charge or refund. */
export interface WalletEntry {
  id: Guid;
  kind: WalletEntryKind;
  amount: number;
  createdAtUtc: string;
  orderId: Guid | null;
  menuDate: IsoDate | null;
  /** A top-up paid by card (R35); false for one at the counter and every other kind. */
  byCard: boolean;
}
/** `GET /api/v1/me/wallet?page=` (route 43, UC-32): the balance and one page of entries, newest first; no wallet yet is 0 and none. */
export interface Wallet {
  balance: number;
  entries: WalletEntry[];
  page: number;
  pageSize: number;
  totalCount: number;
}
/**
 * `GET /api/v1/me/spending?from=&to=` (route 55, UC-40, R38): what the signed-in student paid for orders whose menu date
 * is in the period, both days included, in RON. The totals are the sums of `months`; `orders` is how many orders counted.
 */
export interface StudentSpending {
  from: IsoDate;
  to: IsoDate;
  total: number;
  wallet: number;
  atCounter: number;
  orders: number;
  /** Every calendar month of the period, oldest first; a month with nothing paid as zeros. */
  months: SpendingMonth[];
  /** The dishes with the most money paid, 5 at most. */
  topDishes: SpendingDish[];
}
/** One calendar month of menu dates, `month` as `yyyy-MM`. */
export interface SpendingMonth {
  month: string;
  total: number;
  wallet: number;
  atCounter: number;
  orders: number;
}
/** One dish the student paid for; `name` is null when the dish is no longer stored. */
export interface SpendingDish {
  menuItemId: Guid;
  name: string | null;
  portions: number;
  amount: number;
}
/** `POST /api/v1/me/wallet/card-top-ups` (route 46, R35): 10 to 500 RON by card. */
export interface StartCardTopUpRequest { amount: number; }
/** What Stripe's card fields need for one checkout (D81); `publishableKey` is null with the fake provider (Development). */
export interface CardCheckout { clientSecret: string; publishableKey: string | null; }
/** `POST /api/v1/wallets/top-ups` (route 44, R34): the student by email and 1 to 500 RON in cash. */
export interface TopUpWalletRequest { email: string; amount: number; }
/** `POST /api/v1/wallets/payouts` (route 45, R34): the student's whole balance handed over in cash. */
export interface PayOutWalletRequest { email: string; }
/**
 * The answer of a top-up (201) or a payout (200): who the student is, so the counter can say it, `amount` the cash taken
 * or handed over (positive) and the balance after it (0 after a payout).
 */
export interface WalletMove {
  entryId: Guid;
  studentId: Guid;
  email: string;
  name: string;
  amount: number;
  balance: number;
  createdAtUtc: string;
}

/** `GET /api/v1/menu/forecast` (UC-10, README §10.5): a suggestion for the next working days, never applied to stock (R10). */
export interface DemandForecast {
  /** `ml` (SSA), `baseline` (the same weekday last week, also when SSA falls back) or `fake` (tests). */
  mode: 'ml' | 'baseline' | 'fake';
  /** The forecaster that answered: `ssa-w10`, `seasonal-naive`, `fake`. */
  model: string;
  generatedAtUtc: string;
  historyFrom: IsoDate;
  historyTo: IsoDate;
  historyDays: number;
  days: ForecastDay[];
  /** Every active dish by name with its weight (D45), to split a date's total over a menu not yet published. */
  dishWeights: DishWeight[];
  note: string;
}

/** Total portions forecast for one working day, with its interval (rounded up, lower never below 0). */
export interface ForecastDay {
  date: IsoDate;
  portions: number;
  lower: number;
  upper: number;
  /** The day's published menu by name, each dish with its share of the day (D45); empty while no menu is published. */
  dishes: ForecastDish[];
}

/** One dish's share of its day (D45): the dishes' portions add up to the day's; its bounds stay around its portions. */
export interface ForecastDish {
  menuItemId: Guid;
  name: string;
  portions: number;
  lower: number;
  upper: number;
}

/** A dish's weight (1.0 = an average dish) and the history days with orders it rests on (0: never served, weight 1.0). */
export interface DishWeight {
  menuItemId: Guid;
  name: string;
  weight: number;
  daysServed: number;
}

/**
 * `GET /api/v1/menu/forecast/accuracy` (route 31, README §10.9, D52): the last finished working days with orders, each
 * forecast one working day ahead from the history before it, by the forecaster that answers (`model`) and by the
 * seasonal-naive baseline. The errors come unrounded; the UI formats them. Display only (R10).
 */
export interface ForecastAccuracy {
  /** The forecaster that answered: `ssa-w10`, `seasonal-naive` (also when SSA falls back, D44), `fake`. */
  model: string;
  /** Mean absolute error in portions a day. */
  forecastMae: number;
  /** Mean absolute percentage error of the portions ordered (days with nothing ordered left out). */
  forecastMape: number;
  baselineMae: number;
  baselineMape: number;
  /** Oldest first. */
  days: ForecastAccuracyDay[];
}

export interface ForecastAccuracyDay {
  date: IsoDate;
  ordered: number;
  forecast: number;
  baseline: number;
}

/**
 * `GET /api/v1/menu/forecast/backtest?weeks=` (route 69, README §10.6, D73): the last `weeks` calendar weeks of the
 * history, each forecast from every working day before it by every candidate, the served one first and the baseline
 * among them. Only the weeks every candidate forecast are kept; the errors come unrounded. Display only (R10).
 */
export interface ForecastBacktest {
  /** The forecaster `Ai:Provider` serves now (`seasonal-naive` while the baseline is served, D73). */
  served: string;
  /** Each candidate's mean absolute error over the kept weeks, the served one first. */
  models: BacktestError[];
  /** Oldest first; each week's errors in the models' order. */
  weeks: BacktestWeek[];
}

export interface BacktestError {
  model: string;
  mae: number;
}

export interface BacktestWeek {
  /** The week's Monday. */
  weekOf: IsoDate;
  /** Its working days forecast (fewer than 5 in a holiday week). */
  days: number;
  errors: BacktestError[];
}

/** The four roles of D42, by the name the API returns. */
export type AccountRole = 'Student' | 'Manager' | 'CounterStaff' | 'Administrator';

/** An account as the API shows it (`AccountResponse`): sign-in, verifying a sign-up and `GET /auth/me` return it. */
export interface Account {
  id: Guid;
  email: string;
  name: string;
  role: AccountRole;
}

/** `code`: the administrator's 6-digit authenticator code (R17); the API ignores it for every other role. */
export interface SignInRequest { email: string; password: string; code?: string; }
/** Step 1 of a student's sign-up (R23, R24, D53): `POST /api/v1/accounts/register/code`. `language` is the UI's (D57): the email is written in it, English when missing. */
export interface SendRegistrationCodeRequest { email: string; name: string; password: string; language?: 'ro' | 'en' | 'fr'; }
/** The 202 of step 1 (`SendRegistrationCodeResponse`): the address the code went to and, as UTC instants, when it expires and when a new one may be sent. */
export interface RegistrationCodeSent { email: string; expiresAt: string; resendAt: string; }
/** Step 2: `POST /api/v1/accounts/register/verify`; its 201 is the new `Account`, not signed in. */
export interface VerifyRegistrationRequest { email: string; code: string; }
/** A student's forgotten password, step 1 (R25): `POST /api/v1/accounts/password/reset/code`, 202 with no body for every email of the right shape. */
export interface SendPasswordResetCodeRequest { email: string; language?: 'ro' | 'en' | 'fr'; }
/** Step 2: `POST /api/v1/accounts/password/reset`, 204; it does not sign in. */
export interface ResetPasswordRequest { email: string; code: string; newPassword: string; }
/** The signed-in account's own password (R26): `PUT /api/v1/me/password`, 204 with a new cookie. */
export interface ChangePasswordRequest { currentPassword: string; newPassword: string; }

/** The two roles the administrator manages (R18). */
export type StaffRole = 'Manager' | 'CounterStaff';
/** A staff account as the administrator sees it: `GET /api/v1/accounts/staff` (StaffAccountResponse). */
export interface StaffAccount { id: Guid; email: string; name: string; role: StaffRole; isActive: boolean; }
export interface CreateStaffAccountRequest { email: string; name: string; password: string; role: StaffRole; }
/** An omitted field keeps its value. */
export interface UpdateStaffAccountRequest { role?: StaffRole; isActive?: boolean; }
/** The administrator's new password for a staff account (R26): `PUT /api/v1/accounts/staff/{id}/password`, 204. */
export interface ResetStaffPasswordRequest { password: string; }

/**
 * The signed-in account's own profile (D68, route 49, `ProfileResponse`): `language` is null until one was chosen;
 * `hiddenAllergens` are the allergens a student hides on the menu, in R22's order (always empty for staff).
 */
export interface Profile { id: Guid; email: string; name: string; role: AccountRole; language: 'ro' | 'en' | 'fr' | null; hiddenAllergens: Allergen[]; emailNotifications: NotificationKind[]; }
/** Route 50 (R36, R40): a field left out keeps its value, so the language switch sends only `language`. */
export interface UpdateProfileRequest { name?: string; language?: 'ro' | 'en' | 'fr'; hiddenAllergens?: Allergen[]; emailNotifications?: NotificationKind[]; }

/** What a notification tells a student (D70, R39), in the API's order; also the kinds a student wants by email (R40). */
export const NOTIFICATION_KINDS = ['DishBack', 'CutoffReminder', 'TopUpCredited', 'CounterTopUp', 'CounterPayOut', 'NoShowRecorded'] as const;
export type NotificationKind = (typeof NOTIFICATION_KINDS)[number];
/** One notification (route 56): only the values its kind needs are set; the UI writes the text in its language. */
export interface StudentNotification {
  id: Guid; kind: NotificationKind; createdAtUtc: string; isRead: boolean;
  menuDate: IsoDate | null; menuItemId: Guid | null; dishName: string | null; orderId: Guid | null; amount: number | null;
}
/** One page of the student's notifications, newest first, and the unread count (route 56). */
export interface NotificationsPage { items: StudentNotification[]; page: number; pageSize: number; totalCount: number; unreadCount: number; }
/** Route 57: some ids, or every unread one. */
export type MarkNotificationsReadRequest = { ids: Guid[] } | { all: true };
/** The dishes the student waits for on a day (route 58, R41). */
export interface Waitlist { menuDate: IsoDate; menuItemIds: Guid[]; }
/** A dish the student starred (route 61, R43), as it is now: `isActive` false while the canteen does not offer it. */
export interface FavouriteDish { menuItemId: Guid; name: string; category: string; price: number; isActive: boolean; starredAtUtc: string; }
/** The student's starred dishes, newest first (route 61). */
export interface Favourites { items: FavouriteDish[]; }
/**
 * One sign-in of the account (route 64, R44): `device` the browser and system as the API named them (`Edge · Windows`),
 * null when it could not tell; `current` the session this browser holds.
 */
export interface SignInSession { id: Guid; device: string | null; signedInAtUtc: string; lastSeenAtUtc: string; current: boolean; }
/** The account's open sessions, this one first, then the last seen first (route 64). */
export interface SignInSessions { sessions: SignInSession[]; }
/** Route 52 (R37): the current password, so a session left open cannot delete the account. */
export interface DeleteAccountRequest { password: string; }
/** A student as the administrator sees it (R18 widened by D68, `StudentAccountResponse`). */
export interface StudentAccount { id: Guid; email: string; name: string; isActive: boolean; }
/** One page of students (route 53), by name then email; `totalCount` counts every match of the search. */
export interface StudentAccountsPage { students: StudentAccount[]; page: number; pageSize: number; totalCount: number; }
/** Every staff action the audit log keeps (R45, D78), as the API names it. */
export type AuditAction = 'DishCreated' | 'DishChanged' | 'DishDeactivated' | 'DishReactivated' | 'DishDeleted'
  | 'MenuPublished' | 'MenuChanged' | 'MenuDeleted' | 'StaffCreated' | 'StaffChanged' | 'StaffPasswordReset'
  | 'StudentDeactivated' | 'StudentReactivated' | 'WalletToppedUp' | 'WalletPaidOut';
/** The staff account that acted; `name` and `email` are null once it is deleted (R37). */
export interface AuditActor { id: Guid; name: string | null; email: string | null; }
/** What was acted on: a dish's or menu's `label` copied then (a menu's is its date), an account's `email` read now. */
export interface AuditTarget { id: Guid | null; label: string | null; email: string | null; }
/** One staff action (`AuditEntryResponse`): the action's own values only, the others null. */
export interface AuditEntry {
  id: Guid; atUtc: string; actor: AuditActor; action: AuditAction; target: AuditTarget;
  amount: number | null; previousAmount: number | null; role: StaffRole | null; isActive: boolean | null;
}
/** One page of a period's staff actions, newest first (route 67); `totalCount` counts the whole period. */
export interface AuditLogPage { from: IsoDate; to: IsoDate; entries: AuditEntry[]; page: number; pageSize: number; totalCount: number; }
