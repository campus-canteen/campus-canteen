import { CanteenSettings, IsoDate, IsoTime } from '../models/api.models';
import { activeLanguage, localeOf } from '../state/language.store';

/** One pickup window of a new menu, before the publisher gives it a capacity. */
export interface PickupWindow {
  start: IsoTime;
  end: IsoTime;
}

/**
 * The default pickup windows for a new menu: back to back from the API's pickup start to its end, each
 * `pickupWindowMinutes` long (D3). The API validates at startup that the hours hold a whole number of windows.
 */
export function pickupWindows(settings: CanteenSettings): PickupWindow[] {
  const toMinutes = (time: IsoTime) => { const [hours, minutes] = time.split(':').map(Number); return hours * 60 + minutes; };
  const toTime = (minutes: number): IsoTime => `${String(Math.floor(minutes / 60)).padStart(2, '0')}:${String(minutes % 60).padStart(2, '0')}:00`;
  const start = toMinutes(settings.pickupStartLocal);
  const step = settings.pickupWindowMinutes;
  const count = Math.floor((toMinutes(settings.pickupEndLocal) - start) / step);
  return Array.from({ length: count }, (_, i) => ({ start: toTime(start + i * step), end: toTime(start + (i + 1) * step) }));
}

/**
 * The canteen's day as the API sees it (D31): its today and whether today's orders are closed. The UI never takes
 * "today" or the cutoff from the browser: the API's time zone and its configurable cutoff decide (README §5, R1).
 */
export interface CanteenDay {
  today: IsoDate;
  todayClosed: boolean;
  /** "10:00", for messages. */
  cutoff: string;
}

export function canteenDay(settings: CanteenSettings): CanteenDay {
  return { today: settings.today, todayClosed: settings.todayOrdersClosed, cutoff: settings.orderCutoffLocal.slice(0, 5) };
}

/** Whether orders for the menu date are closed (R1). A hint for the UI only: the API decides. */
export function isClosed(menuDate: IsoDate, day: CanteenDay): boolean {
  return menuDate < day.today || (menuDate === day.today && day.todayClosed);
}

export function addDays(date: IsoDate, days: number): IsoDate {
  const [year, month, day] = date.split('-').map(Number);
  return new Date(Date.UTC(year, month - 1, day + days)).toISOString().slice(0, 10);
}

/**
 * The first day of the month `monthsBack` months before the month of `date`: `('2026-12-15', 5)` is `2026-07-01`, and
 * `monthsBack` 0 the first day of the date's own month. Calendar arithmetic in UTC, like `addDays`.
 */
export function firstOfMonth(date: IsoDate, monthsBack = 0): IsoDate {
  const [year, month] = date.split('-').map(Number);
  return new Date(Date.UTC(year, month - 1 - monthsBack, 1)).toISOString().slice(0, 10);
}

/** A period of days, both included. */
export interface DateRange {
  from: IsoDate;
  to: IsoDate;
}

/**
 * The last `months` calendar months up to `today` (the API's, D31): from the first day of the month `months − 1` before
 * today's to today itself, so the period touches exactly `months` months. `('2026-12-15', 6)` is 1 Jul to 15 Dec 2026.
 */
export function lastMonths(today: IsoDate, months: number): DateRange {
  return { from: firstOfMonth(today, Math.max(1, months) - 1), to: today };
}

/**
 * "Dec 2026" for a month the API gave as `yyyy-MM`, in the app's language ("dec. 2026", "déc. 2026"; D57). In UTC, so
 * the browser's zone never shifts the month.
 */
export function formatMonth(month: string): string {
  const [year, monthOfYear] = month.split('-').map(Number);
  return new Date(Date.UTC(year, monthOfYear - 1, 1)).toLocaleDateString(localeOf(activeLanguage()), { timeZone: 'UTC', month: 'short', year: 'numeric' });
}

/**
 * "Wed 11 Nov" for a menu date, in the app's language ("mie., 11 nov.", "mer. 11 nov."; D57). Calendar arithmetic in
 * UTC, so the browser's zone never shifts the day.
 */
export function formatMenuDate(date: IsoDate): string {
  const [year, month, day] = date.split('-').map(Number);
  return new Date(Date.UTC(year, month - 1, day)).toLocaleDateString(localeOf(activeLanguage()), { timeZone: 'UTC', weekday: 'short', day: 'numeric', month: 'short' });
}

/**
 * "Sun 13 Dec, 09:30" for an instant the API gave in UTC (a wallet entry's `createdAtUtc`), in the canteen's time zone
 * (the settings' `timeZone`, D31) and the app's language; never the browser's zone. An instant without a zone is read as
 * UTC. Formatting only: nothing here reads "now".
 */
export function formatInstant(utc: string, timeZone: string): string {
  const instant = new Date(/[zZ]|[+-]\d\d:\d\d$/.test(utc) ? utc : `${utc}Z`);
  return instant.toLocaleString(localeOf(activeLanguage()), {
    timeZone, weekday: 'short', day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit', hourCycle: 'h23'
  });
}

/** A menu day as a label (a chip, a column's heading): "Today, Tue 24 Nov" for the canteen's today, else "Wed 25 Nov". */
export function dayLabel(date: IsoDate, today: IsoDate | undefined): string {
  const formatted = formatMenuDate(date);
  return date === today ? $localize`:@@shell.student.todayLabel:Today, ${formatted}:date:` : formatted;
}

/** A pickup window in words ("12:00 to 12:15"): the counter, the menu editor and the day report (D57). */
export function windowText(start: IsoTime | string, end: IsoTime | string): string {
  const startTime = start.slice(0, 5);
  const endTime = end.slice(0, 5);
  return $localize`:@@window.range:${startTime}:start: to ${endTime}:end:`;
}

/** Seconds since midnight of an API time (`"09:41:12"`, or `"10:00"`). */
export function secondsOfDay(time: IsoTime | string): number {
  const [hours, minutes, seconds = 0] = time.split(':').map(Number);
  return hours * 3600 + minutes * 60 + seconds;
}

/**
 * The time left to the cutoff in words: "1 h 5 min", "12 min", "45 s". Minutes are rounded up, so the countdown
 * never shows less time than is left; the last minute counts seconds. The units are the SI symbols, the same in all
 * three languages (D57), so nothing here is translated. A no-break space joins each number to its unit, so a line never
 * ends between them ("7 h 4" / "min" in French, L2's shots).
 */
export function formatCountdown(seconds: number): string {
  if (seconds < 60) return `${Math.max(0, seconds)}\u00a0s`;
  const minutes = Math.ceil(seconds / 60);
  const hours = Math.floor(minutes / 60);
  const rest = minutes % 60;
  if (!hours) return `${minutes}\u00a0min`;
  return rest ? `${hours}\u00a0h ${rest}\u00a0min` : `${hours}\u00a0h`;
}

/**
 * What the ticket says about a menu day's cutoff (R1): closed, the countdown when the day is today, or the cutoff of a
 * later day. `countdown` is `CanteenClockStore.countdown()` (empty when not counting).
 */
export function orderDeadline(menuDate: IsoDate, day: CanteenDay, countdown: string): string {
  const cutoff = day.cutoff;
  if (isClosed(menuDate, day)) return $localize`:@@deadline.closed:Ordering closed at ${cutoff}:cutoff:.`;
  if (menuDate === day.today && countdown) return $localize`:@@deadline.countdown:Orders close in ${countdown}:countdown:, at ${cutoff}:cutoff:.`;
  if (menuDate === day.today) return $localize`:@@deadline.today:Orders close today at ${cutoff}:cutoff:.`;
  const date = formatMenuDate(menuDate);
  return $localize`:@@deadline.later:Orders close at ${cutoff}:cutoff: on ${date}:date:.`;
}

/**
 * The share of today's ordering time still left, for the cutoff ring (UI5): the seconds to the cutoff over the seconds
 * from midnight to the cutoff, between 0 and 1. Both come from the API's clock (D31); a cutoff at midnight gives 0.
 */
export function cutoffShare(secondsToCutoff: number, cutoff: IsoTime | string): number {
  const span = secondsOfDay(cutoff);
  return span > 0 ? Math.min(1, Math.max(0, secondsToCutoff / span)) : 0;
}
