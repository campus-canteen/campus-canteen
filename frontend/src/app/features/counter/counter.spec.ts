import { counterWindows, matchesStudent, paymentLabel, takesCash, windowState } from './counter';
import { DayOrder } from '../../core/models/api.models';
import { dayOrder } from '../../../testing/api-fakes';

const at = (time: string) => { const [h, m] = time.split(':').map(Number); return h * 3600 + m * 60; };
const slots = [
  { start: '12:00:00', end: '12:15:00' },
  { start: '12:15:00', end: '12:30:00' },
  { start: '12:30:00', end: '12:45:00' }
];

describe('windowState', () => {
  const window = { start: '12:15:00', end: '12:30:00' };
  const cases: [string, number | null, string][] = [
    ['the time not known yet', null, 'next'],
    ['before its start', at('12:14'), 'next'],
    ['at its start', at('12:15'), 'now'],
    ['a second before its end', at('12:30') - 1, 'now'],
    ['at its end', at('12:30'), 'ended']
  ];
  for (const [when, now, expected] of cases) {
    it(`given ${when}, when asked, then the window is ${expected}`, () => {
      expect(windowState(window, now)).toBe(expected);
    });
  }
});

describe('counterWindows', () => {
  it('given 12:20, when grouped, then the window being served comes first, then the next, then the ended one', () => {
    const windows = counterWindows(slots, [dayOrder({ pickupStart: '12:00:00' })], at('12:20'));

    expect(windows.map(window => [window.start, window.state])).toEqual([
      ['12:15:00', 'now'], ['12:30:00', 'next'], ['12:00:00', 'ended']
    ]);
  });

  it('given orders in two windows, when grouped, then each window holds its own and counts those still to collect', () => {
    const ana = dayOrder({ pickupStart: '12:00:00', status: 'Placed' });
    const bob = dayOrder({ pickupStart: '12:00:00', status: 'PickedUp' });
    const zoe = dayOrder({ pickupStart: '12:30:00', pickupEnd: '12:45:00', status: 'Placed' });

    const windows = counterWindows(slots, [ana, bob, zoe], at('11:00'));

    expect(windows.map(window => [window.start, window.orders.map(order => order.id), window.toCollect])).toEqual([
      ['12:00:00', [ana.id, bob.id], 1], ['12:15:00', [], 0], ['12:30:00', [zoe.id], 1]
    ]);
  });

  it('given an ended window without orders, when grouped, then it is left out, while an empty one to come stays', () => {
    const windows = counterWindows(slots, [], at('12:20'));

    expect(windows.map(window => window.start)).toEqual(['12:15:00', '12:30:00']);
  });

  it('given an order in a window the menu does not list, when grouped, then that window is shown too', () => {
    const late = dayOrder({ pickupStart: '13:00:00', pickupEnd: '13:15:00' });

    const windows = counterWindows(slots.slice(0, 1), [late], null);

    expect(windows.map(window => [window.start, window.end])).toEqual([['12:00:00', '12:15:00'], ['13:00:00', '13:15:00']]);
  });
});

describe('paymentLabel and takesCash (R32)', () => {
  const cases: [DayOrder['payment'], DayOrder['status'], string, boolean][] = [
    ['Wallet', 'Placed', 'Paid from wallet', false],
    ['Wallet', 'NoShow', 'Paid from wallet', false],
    ['AtCounter', 'Placed', 'Pay at counter', true],
    ['AtCounter', 'PickedUp', 'Paid in cash', false],
    ['AtCounter', 'NoShow', 'Not paid', false]
  ];
  for (const [payment, status, label, cash] of cases) {
    it(`given a ${payment} order ${status}, when shown, then it says ${label}`, () => {
      const order = dayOrder({ payment, status });

      expect([paymentLabel(order), takesCash(order)]).toEqual([label, cash]);
    });
  }
});

describe('matchesStudent', () => {
  const stefan = dayOrder({ studentName: 'Ștefan Ionescu (SYNTHETIC)' });
  const cases: [string, boolean][] = [['', true], ['  ', true], ['stefan', true], ['IONESCU', true], ['ana', false]];
  for (const [search, expected] of cases) {
    it(`given the search "${search}", when matched against Ștefan Ionescu, then it is ${expected}`, () => {
      expect(matchesStudent(stefan, search)).toBe(expected);
    });
  }

  it('given an order without a name, when searched for a name, then it does not match', () => {
    expect(matchesStudent(dayOrder({ studentName: null }), 'ana')).toBe(false);
  });
});
