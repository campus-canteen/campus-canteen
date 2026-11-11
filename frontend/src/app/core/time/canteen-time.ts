import { CanteenSettings, IsoDate, IsoTime } from '../models/api.models';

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

/** "Wed 11 Nov" for a menu date (calendar arithmetic in UTC, so the browser's zone never shifts the day). */
export function formatMenuDate(date: IsoDate): string {
  const [year, month, day] = date.split('-').map(Number);
  return new Date(Date.UTC(year, month - 1, day)).toLocaleDateString('en-GB', { timeZone: 'UTC', weekday: 'short', day: 'numeric', month: 'short' });
}
