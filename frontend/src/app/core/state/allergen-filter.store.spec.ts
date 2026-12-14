import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { profile } from '../../../testing/api-fakes';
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
  describe('saved to the account (D68)', () => {
    let http: HttpTestingController;
    const PROFILE = '/api/v1/me/profile';

    beforeEach(() => {
      TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
      http = TestBed.inject(HttpTestingController);
    });

    afterEach(() => http.verify());

    it('given the account hides allergens, when followed, then the filter takes them and keeps a copy on this device', () => {
      const store = TestBed.inject(AllergenFilterStore);

      store.follow();
      http.expectOne(PROFILE).flush(profile({ hiddenAllergens: ['Milk', 'Gluten'] }));

      expect(store.avoided()).toEqual(['Gluten', 'Milk']);
      expect(localStorage.getItem(AVOIDED_ALLERGENS_KEY)).toBe('["Gluten","Milk"]');
    });

    it('given a change while the account is read, when it answers, then the change is kept and saved to the account', () => {
      const store = TestBed.inject(AllergenFilterStore);

      store.follow();
      store.toggle('Eggs');
      http.expectOne(r => r.url === PROFILE && r.method === 'GET').flush(profile({ hiddenAllergens: ['Milk'] }));

      expect(store.avoided()).toEqual(['Eggs']);
      const save = http.expectOne(r => r.url === PROFILE && r.method === 'PUT');
      expect(save.request.body).toEqual({ hiddenAllergens: ['Eggs'] });
      save.flush(profile({ hiddenAllergens: ['Eggs'] }));
    });

    it('given the account followed, when two changes are made, then each is saved in turn, the second after the first answers', () => {
      const store = TestBed.inject(AllergenFilterStore);
      store.follow();
      http.expectOne(PROFILE).flush(profile());

      store.toggle('Milk');
      store.toggle('Fish');

      const first = http.expectOne(PROFILE);
      expect(first.request.body).toEqual({ hiddenAllergens: ['Milk'] });
      first.flush(profile({ hiddenAllergens: ['Milk'] }));
      const second = http.expectOne(PROFILE);
      expect(second.request.body).toEqual({ hiddenAllergens: ['Fish', 'Milk'] });
      second.flush(profile({ hiddenAllergens: ['Fish', 'Milk'] }));
      expect(store.syncFailed()).toBe(false);
    });

    it('given a save refused, when it answers, then the choice stays on this device and the store says it was not saved', () => {
      const store = TestBed.inject(AllergenFilterStore);
      store.follow();
      http.expectOne(PROFILE).flush(profile());

      store.toggle('Milk');
      http.expectOne(PROFILE).flush(null, { status: 500, statusText: 'Error' });

      expect(store.avoided()).toEqual(['Milk']);
      expect(store.syncFailed()).toBe(true);
    });

    it('given the account not read, when the filter changes, then nothing is sent and the device keeps the choice', () => {
      const store = TestBed.inject(AllergenFilterStore);
      store.follow();
      http.expectOne(PROFILE).flush(null, { status: 500, statusText: 'Error' });

      store.toggle('Milk');

      expect(store.avoided()).toEqual(['Milk']);
    });

    it('given a sign-out, when the filter changes afterwards, then nothing is sent to the account', () => {
      const store = TestBed.inject(AllergenFilterStore);
      store.follow();
      http.expectOne(PROFILE).flush(profile({ hiddenAllergens: ['Milk'] }));

      store.clear();
      store.toggle('Fish');

      expect(store.avoided()).toEqual(['Fish']);
    });
  });
});
