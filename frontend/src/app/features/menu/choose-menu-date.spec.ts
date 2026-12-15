import { chooseMenuDate } from './choose-menu-date';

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
