import { addDays, canteenDay, dayLabel, cutoffShare, formatCountdown, formatInstant, formatMenuDate, isClosed, orderDeadline, pickupWindows, secondsOfDay, windowText } from './canteen-time';
import { settings } from '../../../testing/api-fakes';
import { useLanguage } from '../state/language.store';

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

  it('given the default pickup settings, when making the windows, then there are 12 of 15 minutes from 12:00 to 15:00', () => {
    const windows = pickupWindows(settings());

    expect(windows.length).toBe(12);
    expect(windows[0]).toEqual({ start: '12:00:00', end: '12:15:00' });
    expect(windows[11]).toEqual({ start: '14:45:00', end: '15:00:00' });
  });

  it('given half-hour windows from 11:30 to 14:00, when making the windows, then there are 5, back to back', () => {
    const windows = pickupWindows(settings({ pickupStartLocal: '11:30:00', pickupEndLocal: '14:00:00', pickupWindowMinutes: 30 }));

    expect(windows).toEqual([
      { start: '11:30:00', end: '12:00:00' },
      { start: '12:00:00', end: '12:30:00' },
      { start: '12:30:00', end: '13:00:00' },
      { start: '13:00:00', end: '13:30:00' },
      { start: '13:30:00', end: '14:00:00' }
    ]);
  });

  it('given the last day of a month, when adding a day, then it moves to the next month', () => {
    const date = addDays('2026-11-30', 1);

    expect(date).toBe('2026-12-01');
  });

  it('given a menu date, when formatting it, then it shows the weekday, day and month', () => {
    const label = formatMenuDate('2026-11-11');

    expect(label).toBe('Wed 11 Nov');
  });

  for (const [language, expected] of [['ro', 'mie., 11 nov.'], ['fr', 'mer. 11 nov.']] as const) {
    it(`given the app in ${language}, when formatting a menu date, then it is in that language's words and order`, () => {
      useLanguage(language);

      const label = formatMenuDate('2026-11-11');

      useLanguage('en');
      expect(label).toBe(expected);
    });
  }

  it('given the canteen\'s today, when labelling it, then it says today before the date', () => {
    expect(dayLabel('2026-11-02', '2026-11-02')).toBe('Today, Mon 2 Nov');
  });

  it('given another day, or no today yet, when labelling it, then it is the date alone', () => {
    expect(dayLabel('2026-11-04', '2026-11-02')).toBe('Wed 4 Nov');
    expect(dayLabel('2026-11-04', undefined)).toBe('Wed 4 Nov');
  });

  it('given API times with and without seconds, when counting seconds since midnight, then both read right', () => {
    expect(secondsOfDay('09:41:12')).toBe(34872);
    expect(secondsOfDay('10:00')).toBe(36000);
  });

  const countdowns: [number, string][] = [[0, '0 s'], [45, '45 s'], [60, '1 min'], [61, '2 min'], [720, '12 min'], [3600, '1 h'], [3900, '1 h 5 min'], [3601, '1 h 1 min']];
  for (const [seconds, words] of countdowns) {
    it(`given ${seconds} s left, when formatting the countdown, then it reads "${words}", each number joined to its unit`, () => {
      expect(formatCountdown(seconds)).toBe(words.replace(/(\d) /g, '$1\u00a0'));
    });
  }

  it('given a closed menu day, when writing its deadline, then it says ordering closed at the cutoff', () => {
    expect(orderDeadline('2026-11-02', closedDay, '')).toBe('Ordering closed at 10:00.');
  });

  it('given today open with a countdown, when writing its deadline, then it counts down to the cutoff', () => {
    expect(orderDeadline('2026-11-02', openDay, '12 min')).toBe('Orders close in 12 min, at 10:00.');
  });

  it('given today open before the countdown starts, when writing its deadline, then it names today\'s cutoff', () => {
    expect(orderDeadline('2026-11-02', openDay, '')).toBe('Orders close today at 10:00.');
  });

  it('given a later day, when writing its deadline, then it names that day\'s cutoff', () => {
    expect(orderDeadline('2026-11-04', openDay, '12 min')).toBe('Orders close at 10:00 on Wed 4 Nov.');
  });
});

describe('windowText', () => {
  it('given an API start and end with seconds, when worded, then it reads from one time to the other without seconds', () => {
    expect(windowText('12:00:00', '12:15:00')).toBe('12:00 to 12:15');
  });
});

describe('formatInstant', () => {
  const cases: [string, string, string][] = [
    ['winter time', '2026-11-02T07:15:00Z', 'Mon 2 Nov, 09:15'],
    ['summer time', '2026-07-01T07:15:00Z', 'Wed 1 Jul, 10:15'],
    ['an instant past the canteen\'s midnight', '2026-11-02T22:30:00Z', 'Tue 3 Nov, 00:30'],
    ['no zone, read as UTC', '2026-11-02T07:15:00', 'Mon 2 Nov, 09:15']
  ];
  for (const [name, utc, expected] of cases) {
    it(`given ${name}, when shown, then it is ${expected} in the canteen's time zone`, () => {
      expect(formatInstant(utc, 'Europe/Bucharest').replace(/^(\w{3}),/, '$1')).toBe(expected);
    });
  }
});

describe('cutoffShare', () => {
  const cases: [number, string, number][] = [[3600, '10:00:00', 0.1], [36000, '10:00', 1], [0, '10:00:00', 0], [90000, '10:00:00', 1], [60, '00:00:00', 0]];
  for (const [seconds, cutoff, share] of cases) {
    it(`given ${seconds} s to a cutoff at ${cutoff}, when asked, then ${share} of the day before the cutoff is left`, () => {
      const result = cutoffShare(seconds, cutoff);

      expect(result).toBeCloseTo(share);
    });
  }
});
