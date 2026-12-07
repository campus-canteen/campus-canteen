import { TestBed } from '@angular/core/testing';
import { AllergenFilterStore, AVOIDED_ALLERGENS_KEY } from './allergen-filter.store';

describe('AllergenFilterStore', () => {
  beforeEach(() => {
    localStorage.clear();
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('given nothing stored, when created, then no allergen is avoided', () => {
    const store = TestBed.inject(AllergenFilterStore);

    expect(store.avoided()).toEqual([]);
  });

  it('given allergens chosen, when toggled, then they are saved in EU order and read back by a new store', () => {
    const store = TestBed.inject(AllergenFilterStore);

    store.toggle('Milk');
    store.toggle('Gluten');

    expect(store.avoided()).toEqual(['Gluten', 'Milk']);
    expect(localStorage.getItem(AVOIDED_ALLERGENS_KEY)).toBe(JSON.stringify(['Gluten', 'Milk']));

    TestBed.resetTestingModule();
    const reloaded = TestBed.inject(AllergenFilterStore);
    expect(reloaded.avoided()).toEqual(['Gluten', 'Milk']);
  });

  it('given a chosen allergen, when toggled again, then it is removed and the key is cleared when none remain', () => {
    const store = TestBed.inject(AllergenFilterStore);
    store.toggle('Milk');
    store.toggle('Eggs');

    store.toggle('Eggs');
    expect(store.avoided()).toEqual(['Milk']);

    store.toggle('Milk');
    expect(store.avoided()).toEqual([]);
    expect(localStorage.getItem(AVOIDED_ALLERGENS_KEY)).toBeNull();
  });

  it('given allergens chosen, when cleared, then the choice and stored key are removed', () => {
    const store = TestBed.inject(AllergenFilterStore);
    store.toggle('Peanuts');

    store.clear();

    expect(store.avoided()).toEqual([]);
    expect(localStorage.getItem(AVOIDED_ALLERGENS_KEY)).toBeNull();
  });

  it('given storage unavailable, when reading and toggling, then the choice still works for the visit without throwing', () => {
    vi.spyOn(Storage.prototype, 'getItem').mockImplementation(() => { throw new Error('blocked'); });
    vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => { throw new Error('blocked'); });
    vi.spyOn(Storage.prototype, 'removeItem').mockImplementation(() => { throw new Error('blocked'); });

    const store = TestBed.inject(AllergenFilterStore);
    store.toggle('Milk');
    expect(store.avoided()).toEqual(['Milk']);

    store.clear();
    expect(store.avoided()).toEqual([]);
  });
});
