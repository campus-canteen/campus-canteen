export type Guid = string;
export type IsoDate = string;
export type IsoTime = string;
export type OrderStatus = 'Placed' | 'Cancelled' | 'PickedUp' | 'NoShow';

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
}
export interface PlaceOrderResponse {
  id: Guid;
  studentId: Guid;
  menuDate: IsoDate;
  pickupStart: IsoTime;
  lines: { menuItemId: Guid; quantity: number }[];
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
  /** `liked`: the student's rating of the dish (R31), thumbs up `true`, down `false`, none `null`. */
  lines: { menuItemId: Guid; name: string | null; quantity: number; liked: boolean | null }[];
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
  lines: { menuItemId: Guid; name: string | null; quantity: number }[];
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
  dishes: DailyReportDish[];
  slots: DailyReportSlot[];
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
}

export interface PeriodReportDay {
  date: IsoDate;
  cooked: number;
  ordered: number;
  pickedUp: number;
  noShow: number;
  turnedAway: number;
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
