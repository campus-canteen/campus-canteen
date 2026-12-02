import { HttpErrorResponse } from '@angular/common/http';

/** Messages for the API's error codes (README §7); any other code falls back to the API's own detail. */
const messages: Record<string, string> = {
  'Order.OrdersClosed': 'Ordering for this day has closed: its orders can no longer be placed or changed. Pick a later day.',
  'Order.NotFound': 'This order is not among your orders any more. My orders is up to date again.',
  'Order.EmptyLines': 'Keep at least one dish, or cancel the order in My orders.',
  'Order.AlreadyExists': 'You already have an order for this day. Cancel it in My orders to order again.',
  'Order.CancelWindowClosed': 'This order can no longer be cancelled: cancelling closed at the cutoff on its menu day.',
  'Order.InvalidTransition': 'This order is no longer open, so it cannot be changed.',
  'Order.TooEarlyForNoShow': 'This order’s pickup window has not ended yet. Mark it a no-show once the window is over.',
  'Order.NotOnMenuDate': 'This order is for another day. It can only be handed out on its own day.',
  'DailyMenu.SoldOut': 'One of the dishes sold out in the meantime. Check the portions left and try again.',
  'DailyMenu.ItemNotOnMenu': 'One of the dishes is not on this day’s menu any more.',
  'DailyMenu.NotFound': 'There is no menu published for this day.',
  'DailyMenu.AlreadyPublished': 'A menu is already published for this date.',
  'DailyMenu.DateInPast': 'A menu can only be published for today or a later date.',
  'DailyMenu.EmptyEntries': 'Select at least one dish.',
  'DailyMenu.Locked': 'This menu’s day has closed for orders, so the menu can no longer be changed or deleted.',
  'DailyMenu.InUse': 'Students have ordered from this menu, so it cannot be deleted, and a dish or window with orders cannot be removed from it.',
  'DailyMenu.BelowReserved': 'Portions or places cannot go below what students have already ordered. Raise the number and save again.',
  'DailyMenu.EmptySlots': 'Keep at least one pickup window.',
  'DailyMenu.DuplicateItem': 'A dish can be on the menu only once.',
  'DailyMenu.DuplicateSlot': 'Two pickup windows cannot start at the same time.',
  'DailyMenu.UnknownMenuItem': 'One of the dishes no longer exists. Cancel and edit the menu again.',
  'DailyMenu.InvalidPortions': 'Portions per dish must be at least 1.',
  'PickupSlot.Full': 'That pickup window just filled up. Choose another one.',
  'PickupSlot.NotFound': 'That pickup window is not on this day’s menu.',
  'PickupSlot.InvalidCapacity': 'Pickup capacity must be at least 1.',
  'MenuItem.DuplicateName': 'A dish with this name already exists.',
  'MenuItem.NameRequired': 'Enter a dish name.',
  'MenuItem.InvalidPrice': 'Enter a price greater than zero.',
  'MenuItem.Inactive': 'One of the selected dishes is inactive.',
  'MenuItem.InUse': 'This dish is on a published menu, so it cannot be deleted. Deactivate it instead.',
  'MenuItem.NotFound': 'This dish no longer exists. The list is up to date again.',
  'MenuItem.UnknownAllergen': 'One of the allergens is not on the list of 14. Reload the page and choose them again.',
  // The length codes (Account.NameTooLong, Account.PasswordTooShort, Account.PasswordTooLong) keep the API's detail:
  // it names the limit, which is the API's to set (R15). So does Forecast.InvalidLogRange (the longest log download),
  // Report.PeriodTooLong (the longest report period), Forecast.InvalidAccuracyDays (how many days the accuracy checks)
  // and MenuItem.DescriptionTooLong (the longest dish description, R21). Account.EmailDomainNotAllowed names the
  // university domains a student signs up with and Account.CodeResendTooSoon the seconds to wait: both are the API's (R23, R24).
  'Account.InvalidCredentials': 'That email and password do not match an account. Check both and try again.',
  'Account.EmailTaken': 'An account with this email already exists. Sign in instead.',
  'Account.EmailRequired': 'Enter your email.',
  'Account.EmailInvalid': 'Enter an email like name@example.com.',
  'Account.NameRequired': 'Enter your name.',
  'Account.NotFound': 'This account no longer exists. Sign in with another one.',
  'Account.RoleNotStaff': 'Choose Manager or Counter staff.',
  'Account.CodeRequired': 'Enter the 6-digit code your authenticator app shows now. Each code works for about 30 seconds.',
  'Account.RegistrationNotFound': 'There is no sign-up waiting for this email any more. Enter your details again for a new code.',
  'Account.CodeWrong': 'That code is not right. Check the newest email from CampusCanteen and try again.',
  'Account.CodeExpired': 'This code has expired. Send a new code.',
  'Account.CodeAttemptsExceeded': 'Too many wrong codes, so this one no longer works. Send a new code.',
  'Email.SendFailed': 'The email with your code could not be sent just now. Try again in a moment.',
  'Auth.SignInRequired':'Your sign-in has ended. Sign in again to continue.',
  'Auth.Forbidden': 'Your account cannot do this. Sign in with an account that can.',
  'Concurrency.Conflict': 'Someone else changed this at the same moment. Please try again.',
  'Report.PeriodRequired': 'Enter the first and the last day of the period.',
  'Report.InvalidPeriod': 'The period’s first day must be on or before its last day.',
  'Forecast.NotEnoughHistory': 'Not enough order history for a forecast yet: it needs at least 5 past working days with orders.'
};

/** A message for a failed API call: the code's message, else the API's detail, else the fallback. */
export function problemMessage(error: unknown, fallback: string): string {
  if (!(error instanceof HttpErrorResponse)) return fallback;
  const problem = error.error as { code?: string; detail?: string } | null;
  if (problem?.code && messages[problem.code]) return messages[problem.code];
  if (error.status === 0) return 'The canteen server is not reachable. Is the API running?';
  return problem?.detail || fallback;
}

/**
 * A failed call made with `responseType: 'blob'` (a file download) carries its problem details as a blob. This reads
 * them back as JSON, so `problemMessage` and `problemCode` work as for any call; anything else is returned unchanged.
 */
export async function withProblemFromBlob(error: unknown): Promise<unknown> {
  if (!(error instanceof HttpErrorResponse) || !(error.error instanceof Blob)) return error;
  let problem: unknown = null;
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
