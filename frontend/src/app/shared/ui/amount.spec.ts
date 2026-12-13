import { readAmount } from './amount';

describe('readAmount', () => {
  const cases: [string, number | null][] = [['20', 20], [' 12,50 ', 12.5], ['12.50', 12.5], ['', null], ['-5', null], ['1.000,50', null], ['1e3', null]];
  for (const [text, expected] of cases) {
    it(`given "${text}", when read, then it is ${expected}`, () => {
      expect(readAmount(text)).toBe(expected);
    });
  }
});
