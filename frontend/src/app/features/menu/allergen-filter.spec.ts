import { hidesDish, readAvoided } from './allergen-filter';

describe('allergen-filter', () => {
  describe('hidesDish', () => {
    it('given no allergens avoided, when checking a dish, then it is not hidden', () => {
      expect(hidesDish(['Gluten', 'Milk'], [])).toBe(false);
    });

    it('given a dish listing an avoided allergen, when checking, then it is hidden', () => {
      expect(hidesDish(['Gluten', 'Milk'], ['Milk'])).toBe(true);
    });

    it('given a dish listing only other allergens, when checking, then it is not hidden', () => {
      expect(hidesDish(['Gluten', 'Eggs'], ['Milk', 'Peanuts'])).toBe(false);
    });

    it('given a dish with no allergens listed, when checking against any avoided allergen, then it is never hidden', () => {
      expect(hidesDish([], ['Gluten', 'Milk'])).toBe(false);
    });
  });

  describe('readAvoided', () => {
    it('given nothing stored, when parsing, then it returns an empty choice', () => {
      expect(readAvoided(null)).toEqual([]);
      expect(readAvoided('')).toEqual([]);
    });

    it('given valid allergen keys out of order with duplicates, when parsing, then it returns them once in the EU list order', () => {
      expect(readAvoided(JSON.stringify(['Molluscs', 'Milk', 'Gluten', 'Milk']))).toEqual(['Gluten', 'Milk', 'Molluscs']);
    });

    it('given unknown keys or non-string entries, when parsing, then only the 14 known keys are kept', () => {
      expect(readAvoided(JSON.stringify(['Garlic', 'Milk', 42, null, 'Peanuts']))).toEqual(['Peanuts', 'Milk']);
    });

    it('given corrupt JSON or a non-array JSON value, when parsing, then it returns an empty choice without throwing', () => {
      expect(readAvoided('{not json')).toEqual([]);
      expect(readAvoided(JSON.stringify({ Milk: true }))).toEqual([]);
    });
  });
});
