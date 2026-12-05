import { useLanguage } from './language.store';
import { plural } from './plural';

describe('plural', () => {
  const texts = { one: 'one', few: 'few', other: 'other' };

  afterEach(() => useLanguage('en'));

  const cases: { language: 'ro' | 'en' | 'fr'; count: number; expected: string }[] = [
    { language: 'en', count: 1, expected: 'one' },
    { language: 'en', count: 0, expected: 'other' },
    { language: 'en', count: 3, expected: 'other' },
    { language: 'ro', count: 1, expected: 'one' },
    { language: 'ro', count: 2, expected: 'few' },
    { language: 'ro', count: 19, expected: 'few' },
    { language: 'ro', count: 20, expected: 'other' },
    { language: 'fr', count: 0, expected: 'one' },
    { language: 'fr', count: 1, expected: 'one' },
    { language: 'fr', count: 2, expected: 'other' }
  ];

  for (const { language, count, expected } of cases) {
    it(`given the app in ${language}, when the count is ${count}, then the ${expected} text is chosen`, () => {
      useLanguage(language);

      const text = plural(count, texts);

      expect(text).toBe(expected);
    });
  }
});
