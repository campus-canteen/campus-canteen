import { addDays, canteenDay, formatMenuDate, isClosed } from './canteen-time';
import { settings } from '../../../testing/api-fakes';

describe('canteen-time', () => {
  const openDay = { today: '2026-11-02', todayClosed: false, cutoff: '10:00' };
  const closedDay = { ...openDay, todayClosed: true };

  it('given the API settings, when making the canteen day, then it keeps today and shows the cutoff as hh:mm', () => {
    const day = canteenDay(settings({ orderCutoffLocal: '23:59:00', todayOrdersClosed: true }));

    expect(day).toEqual({ today: '2026-11-02', todayClosed: true, cutoff: '23:59' });
  });

  const cases: [string, string, typeof openDay, boolean][] = [
    ['a past day', '2026-11-01', openDay, true],
    ['today before the cutoff', '2026-11-02', openDay, false],
    ['today after the cutoff', '2026-11-02', closedDay, true],
    ['a later day while today is closed', '2026-11-03', closedDay, false]
  ];
  for (const [name, date, day, expected] of cases) {
    it(`given ${name}, when checking it, then closed is ${expected}`, () => {
      const closed = isClosed(date, day);

      expect(closed).toBe(expected);
    });
  }

  it('given the last day of a month, when adding a day, then it moves to the next month', () => {
    const date = addDays('2026-11-30', 1);

    expect(date).toBe('2026-12-01');
  });

  it('given a menu date, when formatting it, then it shows the weekday, day and month', () => {
    const label = formatMenuDate('2026-11-11');

    expect(label).toBe('Wed 11 Nov');
  });
});
