import { HttpErrorResponse } from '@angular/common/http';
import { plural } from '../state/plural';
import { activeLanguage, localeOf } from '../state/language.store';
import { formatRon } from '../../shared/ui/ron.pipe';

/**
 * Messages for the API's error codes (README §7), in the UI's language (D57); any other code falls back to the API's
 * own detail, which stays English. Read when this module loads, which `main.ts` lets happen only after the translations.
 */
const messages: Record<string, string> = {
  'Order.OrdersClosed': $localize`:@@error.Order.OrdersClosed:Ordering for this day has closed: its orders can no longer be placed or changed. Pick a later day.`,
  'Order.NotFound': $localize`:@@error.Order.NotFound:This order is not among your orders any more. My orders is up to date again.`,
  'Order.EmptyLines': $localize`:@@error.Order.EmptyLines:Keep at least one dish, or cancel the order in My orders.`,
  'Order.AlreadyExists': $localize`:@@error.Order.AlreadyExists:You already have an order for this day. Cancel it in My orders to order again.`,
  'Order.CancelWindowClosed': $localize`:@@error.Order.CancelWindowClosed:This order can no longer be cancelled: cancelling closed at the cutoff on its menu day.`,
  'Order.InvalidTransition': $localize`:@@error.Order.InvalidTransition:This order is no longer open, so it cannot be changed.`,
  'Order.TooEarlyForNoShow': $localize`:@@error.Order.TooEarlyForNoShow:This order’s pickup window has not ended yet. Mark it a no-show once the window is over.`,
  'Order.NotOnMenuDate': $localize`:@@error.Order.NotOnMenuDate:This order is for another day. It can only be handed out on its own day.`,
  'Order.TooManyPortions': $localize`:@@error.Order.TooManyPortions:One order can take only part of each dish, so others can order it too. Take fewer portions of it and try again.`,
  'DailyMenu.SoldOut': $localize`:@@error.DailyMenu.SoldOut:One of the dishes sold out in the meantime. Check the portions left and try again.`,
  'Waitlist.NotSoldOut': $localize`:@@error.Waitlist.NotSoldOut:This dish has portions again: add it to your cart instead.`,
  'Session.NotFound': $localize`:@@error.Session.NotFound:That device was already signed out.`,
  'DailyMenu.ItemNotOnMenu': $localize`:@@error.DailyMenu.ItemNotOnMenu:One of the dishes is not on this day’s menu any more.`,
  'DailyMenu.NotFound': $localize`:@@error.DailyMenu.NotFound:There is no menu published for this day.`,
  'DailyMenu.AlreadyPublished': $localize`:@@error.DailyMenu.AlreadyPublished:A menu is already published for this date.`,
  'DailyMenu.DateInPast': $localize`:@@error.DailyMenu.DateInPast:A menu can only be published for today or a later date.`,
  'DailyMenu.EmptyEntries': $localize`:@@error.DailyMenu.EmptyEntries:Select at least one dish.`,
  'DailyMenu.Locked': $localize`:@@error.DailyMenu.Locked:This menu’s day has closed for orders, so the menu can no longer be changed or deleted.`,
  'DailyMenu.InUse': $localize`:@@error.DailyMenu.InUse:Students have ordered from this menu, so it cannot be deleted, and a dish or window with orders cannot be removed from it.`,
  'DailyMenu.BelowReserved': $localize`:@@error.DailyMenu.BelowReserved:Portions or places cannot go below what students have already ordered. Raise the number and save again.`,
  'DailyMenu.EmptySlots': $localize`:@@error.DailyMenu.EmptySlots:Keep at least one pickup window.`,
  'DailyMenu.DuplicateItem': $localize`:@@error.DailyMenu.DuplicateItem:A dish can be on the menu only once.`,
  'DailyMenu.DuplicateSlot': $localize`:@@error.DailyMenu.DuplicateSlot:Two pickup windows cannot start at the same time.`,
  'DailyMenu.UnknownMenuItem': $localize`:@@error.DailyMenu.UnknownMenuItem:One of the dishes no longer exists. Cancel and edit the menu again.`,
  'DailyMenu.InvalidPortions': $localize`:@@error.DailyMenu.InvalidPortions:Portions per dish must be at least 1.`,
  // R31 (D65). The request's own codes (EmptyRatings, MenuItemRequired, LikedRequired, DuplicateDish) never come from the
  // order page, which sends one dish with true or false; their detail is the fallback.
  'DishRating.OrderNotPickedUp': $localize`:@@error.DishRating.OrderNotPickedUp:Only an order you picked up can be rated. Rate it after lunch.`,
  'DishRating.RatingClosed': $localize`:@@error.DishRating.RatingClosed:This order can no longer be rated: rating closes a week after its day.`,
  'DishRating.DishNotOnOrder': $localize`:@@error.DishRating.DishNotOnOrder:This dish is not on this order any more. Reload the page and try again.`,
  'Cart.MenuDateRequired': $localize`:@@error.Cart.MenuDateRequired:Choose a day for your ticket first.`,
  'Cart.MenuItemRequired': $localize`:@@error.Cart.MenuItemRequired:One of the dishes on your ticket is not known. Take it off and add it again from the menu.`,
  'Cart.InvalidQuantity': $localize`:@@error.Cart.InvalidQuantity:Each dish on your ticket needs at least one portion.`,
  'Cart.DuplicateLine': $localize`:@@error.Cart.DuplicateLine:A dish is on your ticket twice. Take one off and try again.`,
  'PickupSlot.Full': $localize`:@@error.PickupSlot.Full:That pickup window just filled up. Choose another one.`,
  'PickupSlot.NotFound': $localize`:@@error.PickupSlot.NotFound:That pickup window is not on this day’s menu.`,
  'PickupSlot.InvalidCapacity': $localize`:@@error.PickupSlot.InvalidCapacity:Pickup capacity must be at least 1.`,
  'MenuItem.DuplicateName': $localize`:@@error.MenuItem.DuplicateName:A dish with this name already exists.`,
  'MenuItem.NameRequired': $localize`:@@error.MenuItem.NameRequired:Enter a dish name.`,
  'MenuItem.InvalidPrice': $localize`:@@error.MenuItem.InvalidPrice:Enter a price greater than zero.`,
  'MenuItem.Inactive': $localize`:@@error.MenuItem.Inactive:One of the selected dishes is inactive.`,
  'MenuItem.InUse': $localize`:@@error.MenuItem.InUse:This dish is on a published menu, so it cannot be deleted. Deactivate it instead.`,
  'MenuItem.NotFound': $localize`:@@error.MenuItem.NotFound:This dish no longer exists. The list is up to date again.`,
  'MenuItem.UnknownAllergen': $localize`:@@error.MenuItem.UnknownAllergen:One of the allergens is not on the list of 14. Reload the page and choose them again.`,
  // The length codes (Account.NameTooLong, Account.PasswordTooShort, Account.PasswordTooLong) keep the API's detail:
  // it names the limit, which is the API's to set (R15). So does Forecast.InvalidLogRange (the longest log download),
  // Forecast.InvalidAccuracyDays (how many days the accuracy checks), Forecast.InvalidBacktestWeeks (how many weeks the
  // backtest compares, D73)
  // and MenuItem.DescriptionTooLong (the longest dish description, R21). Account.EmailDomainNotAllowed names the
  // university domains a student signs up with and Account.CodeResendTooSoon the seconds to wait: both are the API's (R23, R24).
  'Account.InvalidCredentials': $localize`:@@error.Account.InvalidCredentials:That email and password do not match an account. Check both and try again.`,
  'Account.EmailTaken': $localize`:@@error.Account.EmailTaken:An account with this email already exists. Sign in instead.`,
  'Account.EmailRequired': $localize`:@@error.Account.EmailRequired:Enter your email.`,
  'Account.EmailInvalid': $localize`:@@error.Account.EmailInvalid:Enter an email like name@example.com.`,
  'Account.NameRequired': $localize`:@@error.Account.NameRequired:Enter your name.`,
  'Account.NotFound': $localize`:@@error.Account.NotFound:This account no longer exists. Sign in with another one.`,
  'Account.RoleNotStaff': $localize`:@@error.Account.RoleNotStaff:Choose Manager or Counter staff.`,
  'Account.CodeRequired': $localize`:@@error.Account.CodeRequired:Enter the 6-digit code your authenticator app shows now. Each code works for about 30 seconds.`,
  'Account.RegistrationNotFound': $localize`:@@error.Account.RegistrationNotFound:There is no sign-up waiting for this email any more. Enter your details again for a new code.`,
  'Account.CodeWrong': $localize`:@@error.Account.CodeWrong:That code is not right. Check the newest email from CampusCanteen and try again.`,
  'Account.CodeExpired': $localize`:@@error.Account.CodeExpired:This code has expired. Send a new code.`,
  'Account.CodeAttemptsExceeded': $localize`:@@error.Account.CodeAttemptsExceeded:Too many wrong codes, so this one no longer works. Send a new code.`,
  'Account.CurrentPasswordWrong': $localize`:@@error.Account.CurrentPasswordWrong:Your current password is not right. Type the one you sign in with now.`,
  // R36, R37 (D68). Account.LanguageInvalid and Account.AllergensInvalid never come from the profile's own controls,
  // which send only the three languages and the 14 allergens; they say what to do if an old page sends them.
  'Account.HasOrderToCollect': $localize`:@@error.Account.HasOrderToCollect:You still have an order to collect. Cancel it in My orders, or collect it first, then delete your account.`,
  'Account.WalletNotEmpty': $localize`:@@error.Account.WalletNotEmpty:Your wallet still holds money. Ask the counter staff to pay it out, then delete your account.`,
  'Account.LanguageInvalid': $localize`:@@error.Account.LanguageInvalid:Choose Română, English or Français.`,
  'Account.AllergensInvalid': $localize`:@@error.Account.AllergensInvalid:One of the allergens is not on the list of 14. Reload the page and choose them again.`,
  'Email.SendFailed': $localize`:@@error.Email.SendFailed:The email with your code could not be sent just now. Try again in a moment.`,
  'Auth.SignInRequired': $localize`:@@error.Auth.SignInRequired:Your sign-in has ended. Sign in again to continue.`,
  'Auth.Forbidden': $localize`:@@error.Auth.Forbidden:Your account cannot do this. Sign in with an account that can.`,
  'Concurrency.Conflict': $localize`:@@error.Concurrency.Conflict:Someone else changed this at the same moment. Please try again.`,
  'Report.PeriodRequired': $localize`:@@error.Report.PeriodRequired:Enter the first and the last day of the period.`,
  'Report.InvalidPeriod': $localize`:@@error.Report.InvalidPeriod:The period’s first day must be on or before its last day.`,
  // R38 (route 55). Spending.PeriodTooLong names the longest period, which the API sets: it is in `numbered`.
  'Spending.PeriodRequired': $localize`:@@error.Spending.PeriodRequired:Enter the first and the last day of the period.`,
  'Spending.InvalidPeriod': $localize`:@@error.Spending.InvalidPeriod:The period’s first day must be on or before its last day.`,
  // D66. Wallet.InsufficientFunds and Wallet.InvalidTopUp name amounts the API sets: they are in `numbered`.
  'Order.PaymentInvalid': $localize`:@@error.Order.PaymentInvalid:Choose how to pay: from your wallet or at the counter.`,
  'Wallet.NotFound': $localize`:@@error.Wallet.NotFound:Your wallet could not be found. Pay at the counter, or ask the counter staff.`,
  'Wallet.Empty': $localize`:@@error.Wallet.Empty:This wallet holds nothing, so there is nothing to pay out.`,
  // R45 (routes 67, 68). Audit.InvalidPeriod names the longest period, which the API sets: it is in `numbered`.
  'Audit.InvalidPage': $localize`:@@error.Audit.InvalidPage:That page of the audit log does not exist. Press Show to start from the first page.`,
  'Payment.Unavailable': $localize`:@@error.Payment.Unavailable:Card payments are not available now. Try again in a few minutes, or top up at the counter.`
};

/** An amount the API gave, in RON in the UI's language (`12,50 RON`). */
function ron(amount: number): string {
  return formatRon(amount, localeOf(activeLanguage()));
}

/**
 * Codes whose message holds a number the API sets (its minimum history, its longest period): the UI words the message
 * and takes the numbers from the API's detail, in their order, so it never hardcodes a limit (rule 3). A detail whose
 * numbers cannot be read keeps the API's own words.
 */
const numbered: Record<string, (numbers: number[]) => string | null> = {
  'Forecast.NotEnoughHistory': numbers => {
    const shortfall = historyText(numbers);
    return shortfall && `${$localize`:@@error.Forecast.NotEnoughHistory:Not enough order history for a forecast yet.`} ${shortfall}`;
  },
  // R30 (D62): the minutes come from the API's detail, since the API sets how long a lock lasts.
  'Account.TooManySignIns': ([minutes]) => (minutes === undefined ? null : plural(minutes, {
    one: $localize`:@@error.Account.TooManySignIns.one:Too many wrong sign-ins. Try again in ${minutes}:minutes: minute.`,
    few: $localize`:@@error.Account.TooManySignIns.few:Too many wrong sign-ins. Try again in ${minutes}:minutes: minutes.`,
    other: $localize`:@@error.Account.TooManySignIns.other:Too many wrong sign-ins. Try again in ${minutes}:minutes: minutes.`
  })),
  // R33: what the wallet holds and what the order or change needs, both from the detail.
  'Wallet.InsufficientFunds': ([balance, needed]) => (balance === undefined || needed === undefined ? null
    : $localize`:@@error.Wallet.InsufficientFunds:Your wallet holds ${ron(balance)}:balance:, and this needs ${ron(needed)}:needed:. Top it up on the Wallet page, or pay at the counter.`),
  // R34, R35: the counter's and the card's ranges are the API's.
  'Wallet.InvalidTopUp': ([min, max]) => (min === undefined || max === undefined ? null
    : $localize`:@@error.Wallet.InvalidTopUp:Enter an amount from ${ron(min)}:min: to ${ron(max)}:max:, with at most two decimals.`),
  'Report.PeriodTooLong': ([max]) => (max === undefined ? null : plural(max, {
    one: $localize`:@@error.Report.PeriodTooLong.one:A report period covers at most ${max}:max: day. Pick a shorter one.`,
    few: $localize`:@@error.Report.PeriodTooLong.few:A report period covers at most ${max}:max: days. Pick a shorter one.`,
    other: $localize`:@@error.Report.PeriodTooLong.other:A report period covers at most ${max}:max: days. Pick a shorter one.`
  })),
  // R45: a missing, reversed or too long period is one code; the longest period is the API's.
  'Audit.InvalidPeriod': ([max]) => (max === undefined ? null : plural(max, {
    one: $localize`:@@error.Audit.InvalidPeriod.one:Choose a first and a last day, the first on or before the last, at most ${max}:max: day in all.`,
    few: $localize`:@@error.Audit.InvalidPeriod.few:Choose a first and a last day, the first on or before the last, at most ${max}:max: days in all.`,
    other: $localize`:@@error.Audit.InvalidPeriod.other:Choose a first and a last day, the first on or before the last, at most ${max}:max: days in all.`
  })),
  // R38: the longest period of the student's spending is the API's.
  'Spending.PeriodTooLong': ([max]) => (max === undefined ? null : plural(max, {
    one: $localize`:@@error.Spending.PeriodTooLong.one:Your spending shows at most ${max}:max: day at a time. Pick a shorter period.`,
    few: $localize`:@@error.Spending.PeriodTooLong.few:Your spending shows at most ${max}:max: days at a time. Pick a shorter period.`,
    other: $localize`:@@error.Spending.PeriodTooLong.other:Your spending shows at most ${max}:max: days at a time. Pick a shorter period.`
  }))
};

/**
 * The numbers in the API's detail, in order ("needs at least 10 working days …; there are 3." gives 10, 3; "holds 4.50
 * RON" gives 4.5). A full stop that ends a sentence is not a decimal point: a decimal needs a digit after it.
 */
function detailNumbers(error: unknown): number[] {
  return (problemDetail(error).match(/\d+(?:\.\d+)?/g) ?? []).map(Number);
}

/** How much order history the forecast needs and has, from `Forecast.NotEnoughHistory`'s numbers (need, have). */
function historyText([need, have]: number[]): string | null {
  if (need === undefined || have === undefined) return null;
  return plural(need, {
    one: $localize`:@@error.history.one:It needs at least ${need}:need: working day with orders; so far: ${have}:have:.`,
    few: $localize`:@@error.history.few:It needs at least ${need}:need: working days with orders; so far: ${have}:have:.`,
    other: $localize`:@@error.history.other:It needs at least ${need}:need: working days with orders; so far: ${have}:have:.`
  });
}

/**
 * The history a forecast or its accuracy check needs and has, in the UI's language, for `Forecast.NotEnoughHistory`
 * ("It needs at least 10 working days with orders; so far: 3."), or the API's own detail when its numbers cannot be read.
 * The accuracy's empty state uses it under its own heading, since the app-wide message speaks of the forecast.
 */
export function historyShortfall(error: unknown): string {
  return historyText(detailNumbers(error)) ?? problemDetail(error);
}

/** A message for a failed API call: the code's message, else the API's detail, else the fallback. */
export function problemMessage(error: unknown, fallback: string): string {
  if (!(error instanceof HttpErrorResponse)) return fallback;
  const problem = error.error as { code?: string; detail?: string } | null;
  if (problem?.code && messages[problem.code]) return messages[problem.code];
  const withNumbers = problem?.code ? numbered[problem.code]?.(detailNumbers(error)) : null;
  if (withNumbers) return withNumbers;
  if (error.status === 0) return $localize`:@@error.unreachable:The canteen server is not reachable. Is the API running?`;
  return problem?.detail || fallback;
}

/**
 * A failed call made with `responseType: 'blob'` (a file download) carries its problem details as a blob. This reads
 * them back as JSON, so `problemMessage` and `problemCode` work as for any call; anything else is returned unchanged.
 */
export async function withProblemFromBlob(error: unknown): Promise<unknown> {
  if (!(error instanceof HttpErrorResponse) || !(error.error instanceof Blob)) return error;
  let problem: unknown;
  try {
    problem = JSON.parse(await error.error.text());
  } catch {
    problem = null;
  }
  return new HttpErrorResponse({ error: problem, headers: error.headers, status: error.status, statusText: error.statusText, url: error.url ?? undefined });
}

/** The API's own words for a failed call (its `detail`), or an empty string: for a code whose app-wide message is another page's. */
export function problemDetail(error: unknown): string {
  return error instanceof HttpErrorResponse ? (error.error as { detail?: string } | null)?.detail ?? '' : '';
}

/** The API's error code of a failed call (`Account.EmailTaken`), or an empty string. */
export function problemCode(error: unknown): string {
  return error instanceof HttpErrorResponse ? (error.error as { code?: string } | null)?.code ?? '' : '';
}
