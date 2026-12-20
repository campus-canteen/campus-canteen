import { IsoDate } from '../../core/models/api.models';

/**
 * The day the menu page shows (teacher's review MIN-03): the `wanted` day (the one asked for, else the cart's) when it
 * is published; else the first published day still open for orders; else the first published day; else none (`''`).
 * `dates` are the published days in order; `isClosed` says whether a day's orders are closed.
 */
export function chooseMenuDate(dates: IsoDate[], wanted: IsoDate | undefined, isClosed: (date: IsoDate) => boolean): IsoDate {
  if (wanted && dates.includes(wanted)) return wanted;
  return dates.find(date => !isClosed(date)) ?? dates[0] ?? '';
}

/**
 * The day *Order again* fills (Sprint 9 item 1): among the published `dates`, those still open for orders and without a
 * placed order of the student (`ordered`, R11; a hint, the API decides); the `wanted` day (the cart's) when it is one of
 * them, else the first; else none (`''`).
 */
export function chooseAgainDate(dates: IsoDate[], wanted: IsoDate | undefined, isClosed: (date: IsoDate) => boolean, ordered: ReadonlySet<IsoDate>): IsoDate {
  const free = dates.filter(date => !isClosed(date) && !ordered.has(date));
  if (wanted && free.includes(wanted)) return wanted;
  return free[0] ?? '';
}
