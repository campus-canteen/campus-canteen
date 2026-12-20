import { chooseAgainDate, chooseMenuDate } from './choose-menu-date';

describe('chooseMenuDate', () => {
  const dates = ['2026-12-14', '2026-12-15', '2026-12-16'];
  const closedBefore = (day: string) => (date: string) => date < day;

  it('given the wanted day is published, when choosing, then it is the wanted day, even a closed one', () => {
    const date = chooseMenuDate(dates, '2026-12-14', closedBefore('2026-12-15'));

    expect(date).toBe('2026-12-14');
  });

  it('given the wanted day is not published, when choosing, then it is the first day still open', () => {
    const date = chooseMenuDate(dates, '2026-12-20', closedBefore('2026-12-15'));

    expect(date).toBe('2026-12-15');
  });

  it('given no day is wanted, when choosing, then it is the first day still open', () => {
    const date = chooseMenuDate(dates, undefined, closedBefore('2026-12-16'));

    expect(date).toBe('2026-12-16');
  });

  it('given every day is closed, when choosing, then it is the first published day', () => {
    const date = chooseMenuDate(dates, undefined, () => true);

    expect(date).toBe('2026-12-14');
  });

  it('given no day is published, when choosing, then there is none', () => {
    const date = chooseMenuDate([], '2026-12-14', () => false);

    expect(date).toBe('');
  });
});

describe('chooseAgainDate (Sprint 9 item 1)', () => {
  const dates = ['2026-12-14', '2026-12-15', '2026-12-16'];
  const closedBefore = (day: string) => (date: string) => date < day;
  const none = new Set<string>();

  it('given the cart\'s day open and free, when choosing, then it is that day', () => {
    expect(chooseAgainDate(dates, '2026-12-16', closedBefore('2026-12-14'), none)).toBe('2026-12-16');
  });

  it('given the cart\'s day closed, when choosing, then it is the first open day', () => {
    expect(chooseAgainDate(dates, '2026-12-14', closedBefore('2026-12-15'), none)).toBe('2026-12-15');
  });

  it('given an order placed on the first open day, when choosing, then it is the next open day', () => {
    expect(chooseAgainDate(dates, undefined, closedBefore('2026-12-14'), new Set(['2026-12-14']))).toBe('2026-12-15');
  });

  it('given the cart\'s day holds an order, when choosing, then another open day is chosen', () => {
    expect(chooseAgainDate(dates, '2026-12-15', closedBefore('2026-12-14'), new Set(['2026-12-15']))).toBe('2026-12-14');
  });

  it('given every open day holds an order, when choosing, then there is none', () => {
    expect(chooseAgainDate(dates, undefined, closedBefore('2026-12-16'), new Set(['2026-12-16']))).toBe('');
  });
});
