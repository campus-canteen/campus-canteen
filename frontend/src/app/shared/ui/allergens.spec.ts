import { NO_ALLERGENS, allergenWords } from './allergens';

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
});
