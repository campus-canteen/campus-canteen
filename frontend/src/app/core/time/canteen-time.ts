import { IsoDate } from '../models/api.models';

/** The canteen's time zone and order cutoff (README §5, R1); the API's appsettings.json holds the same values. */
export const CANTEEN_TIME_ZONE = 'Europe/Bucharest';
export const ORDER_CUTOFF = '10:00';

const dateParts = new Intl.DateTimeFormat('en-CA', {
  timeZone: CANTEEN_TIME_ZONE, year: 'numeric', month: '2-digit', day: '2-digit', hour: '2-digit', minute: '2-digit', hourCycle: 'h23'
});

function canteenNow(): { date: IsoDate; time: string } {
  const parts = Object.fromEntries(dateParts.formatToParts(new Date()).map(part => [part.type, part.value]));
  return { date: `${parts['year']}-${parts['month']}-${parts['day']}`, time: `${parts['hour']}:${parts['minute']}` };
}

/** Today in the canteen's time zone, not the browser's or UTC (an ISO string from toISOString is UTC). */
export function canteenToday(): IsoDate {
  return canteenNow().date;
}

export function addDays(date: IsoDate, days: number): IsoDate {
  const [year, month, day] = date.split('-').map(Number);
  return new Date(Date.UTC(year, month - 1, day + days)).toISOString().slice(0, 10);
}

/** Whether orders for the menu date are closed (R1). A hint for the UI only: the API decides. */
export function isPastCutoff(menuDate: IsoDate): boolean {
  const now = canteenNow();
  return now.date > menuDate || (now.date === menuDate && now.time >= ORDER_CUTOFF);
}

/** "Mon 16 Nov" for a menu date. */
export function formatMenuDate(date: IsoDate): string {
  const [year, month, day] = date.split('-').map(Number);
  return new Date(Date.UTC(year, month - 1, day)).toLocaleDateString('en-GB', { timeZone: 'UTC', weekday: 'short', day: 'numeric', month: 'short' });
}
