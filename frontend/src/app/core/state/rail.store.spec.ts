import { TestBed } from '@angular/core/testing';
import { RAIL_KEY, RailStore } from './rail.store';

describe('RailStore', () => {
  beforeEach(() => localStorage.clear());

  afterEach(() => vi.restoreAllMocks());

  it('given nothing stored, when created, then the rail is shown', () => {
    const store = TestBed.inject(RailStore);

    expect(store.collapsed()).toBe(false);
  });

  it('given the rail hidden before, when created, then it opens as the strip', () => {
    localStorage.setItem(RAIL_KEY, 'hidden');

    const store = TestBed.inject(RailStore);

    expect(store.collapsed()).toBe(true);
  });

  it('given a stored value that is not a state, when created, then the rail is shown', () => {
    localStorage.setItem(RAIL_KEY, 'sideways');

    const store = TestBed.inject(RailStore);

    expect(store.collapsed()).toBe(false);
  });

  it('given the rail shown, when toggled twice, then it hides and is stored, then shows and the stored choice is removed', () => {
    const store = TestBed.inject(RailStore);

    store.toggle();
    expect(store.collapsed()).toBe(true);
    expect(localStorage.getItem(RAIL_KEY)).toBe('hidden');

    store.toggle();
    expect(store.collapsed()).toBe(false);
    expect(localStorage.getItem(RAIL_KEY)).toBeNull();
  });

  it('given a localStorage that throws, when created and toggled, then the rail is shown and still hides for the visit', () => {
    vi.spyOn(Storage.prototype, 'getItem').mockImplementation(() => { throw new Error('denied'); });
    vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => { throw new Error('denied'); });

    const store = TestBed.inject(RailStore);
    expect(store.collapsed()).toBe(false);

    store.toggle();
    expect(store.collapsed()).toBe(true);
  });
});
