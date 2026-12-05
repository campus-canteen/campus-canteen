import { ALLERGENS } from '../../core/models/api.models';
import { ALLERGEN_NAMES, NO_ALLERGENS, allergenWords } from './allergens';

describe('allergenWords', () => {
  it('given allergens, when put in words, then they are joined in their order', () => {
    const result = allergenWords(['Gluten', 'Milk', 'Eggs']);

    expect(result).toBe('Gluten, Milk, Eggs');
  });

  it('given none, when put in words, then it says none are listed, never that there are none', () => {
    const result = allergenWords([]);

    expect(result).toBe('No allergens listed');
    expect(NO_ALLERGENS).toBe(result);
  });

  it('given the 14 allergens, when named, then each has a name to translate', () => {
    expect(Object.keys(ALLERGEN_NAMES)).toEqual([...ALLERGENS]);
    expect(ALLERGENS.every(allergen => ALLERGEN_NAMES[allergen].length > 0)).toBe(true);
  });
});
