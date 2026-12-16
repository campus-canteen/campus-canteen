import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Account } from '../models/api.models';
import { AllergenFilterStore, AVOIDED_ALLERGENS_KEY } from './allergen-filter.store';
import { CartStore } from './cart.store';
import { NotificationsStore } from './notifications.store';
import { WalletStore } from './wallet.store';
import { SessionStore } from './session.store';
import { account, dish, problem } from '../../../testing/api-fakes';
import { loadCart } from '../../../testing/cart';

describe('SessionStore', () => {
  let store: SessionStore;
  let http: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    store = TestBed.inject(SessionStore);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('given nothing asked yet, when asking who is signed in, then it asks the API once and remembers the answer', () => {
    const answers: (Account | null)[] = [];

    store.current().subscribe(a => answers.push(a));
    http.expectOne('/api/v1/auth/me').flush(account());
    store.current().subscribe(a => answers.push(a));

    expect(answers.map(a => a?.name)).toEqual(['Ana Pop (SYNTHETIC)', 'Ana Pop (SYNTHETIC)']);
    expect(store.account()?.role).toBe('Student');
  });

  it('given no sign-in cookie, when asking, then nobody is signed in and that is remembered', () => {
    const answers: (Account | null)[] = [];

    store.current().subscribe(a => answers.push(a));
    http.expectOne('/api/v1/auth/me').flush(problem('Auth.SignInRequired', 401).body, problem('Auth.SignInRequired', 401).init);
    store.current().subscribe(a => answers.push(a));

    expect(answers).toEqual([null, null]);
    expect(store.account()).toBeNull();
  });

  it('given an allergen filter left by a student who never signed out, when the API says nobody is signed in, then the filter is forgotten', () => {
    const filter = TestBed.inject(AllergenFilterStore);
    filter.toggle('Milk');

    store.current().subscribe();
    http.expectOne('/api/v1/auth/me').flush(problem('Auth.SignInRequired', 401).body, problem('Auth.SignInRequired', 401).init);

    expect(filter.avoided()).toEqual([]);
    expect(localStorage.getItem(AVOIDED_ALLERGENS_KEY)).toBeNull();
  });

  it('given the API unreachable, when asking, then nobody is signed in for now and the next call asks again', () => {
    const answers: (Account | null)[] = [];

    store.current().subscribe(a => answers.push(a));
    http.expectOne('/api/v1/auth/me').error(new ProgressEvent('error'), { status: 0, statusText: 'Unknown Error' });
    store.current().subscribe(a => answers.push(a));
    http.expectOne('/api/v1/auth/me').flush(account());

    expect(answers.map(a => a?.name ?? null)).toEqual([null, 'Ana Pop (SYNTHETIC)']);
  });

  it('given an allergen filter, when the API is unreachable, then the filter stays', () => {
    const filter = TestBed.inject(AllergenFilterStore);
    filter.toggle('Milk');

    store.current().subscribe();
    http.expectOne('/api/v1/auth/me').error(new ProgressEvent('error'), { status: 0, statusText: 'Unknown Error' });

    expect(filter.avoided()).toEqual(['Milk']);
  });

  it('given a sign-in, when it succeeded, then the account is known without asking the API', () => {
    store.signedIn(account({ role: 'Manager' }));
    let answer: Account | null = null;

    store.current().subscribe(a => answer = a);

    expect(answer!.role).toBe('Manager');
  });

  it('given a student with a cart, when signing out, then the API signs out, nobody is signed in and the cart is empty here', () => {
    store.signedIn(account());
    const cart = TestBed.inject(CartStore);
    loadCart(cart, http, '2026-11-03', [[dish(), 1]]);

    store.signOut().subscribe();
    const request = http.expectOne('/api/v1/auth/sign-out');
    request.flush(null, { status: 204, statusText: 'No Content' });

    expect(request.request.method).toBe('POST');
    expect(store.account()).toBeNull();
    expect(cart.count()).toBe(0);
    expect(cart.date()).toBe('');
  });

  it('given a cart change waiting to be saved, when signing out, then it is saved first and the API signs out after', () => {
    store.signedIn(account());
    const cart = TestBed.inject(CartStore);
    loadCart(cart, http, '2026-11-03');
    cart.add(dish({ id: 'soup' }));

    store.signOut().subscribe();
    http.expectNone('/api/v1/auth/sign-out');
    const save = http.expectOne({ method: 'PUT', url: '/api/v1/cart' });
    save.flush(null);
    http.expectOne('/api/v1/auth/sign-out').flush(null, { status: 204, statusText: 'No Content' });

    expect(save.request.body.lines).toEqual([{ menuItemId: 'soup', quantity: 1 }]);
    expect(store.account()).toBeNull();
  });

  it('given the sign-in ended, when the API says so, then the cart and allergen filter are forgotten here', () => {
    const cart = TestBed.inject(CartStore);
    const filter = TestBed.inject(AllergenFilterStore);
    loadCart(cart, http, '2026-11-03', [[dish(), 1]]);
    filter.toggle('Milk');

    store.ended();

    expect(cart.count()).toBe(0);
    expect(cart.date()).toBe('');
    expect(filter.avoided()).toEqual([]);
    expect(localStorage.getItem(AVOIDED_ALLERGENS_KEY)).toBeNull();
  });

  it('given a balance read, when the sign-in ended, then it is forgotten here', () => {
    const wallet = TestBed.inject(WalletStore);
    wallet.load();
    http.expectOne(r => r.url === '/api/v1/me/wallet').flush({ balance: 20, entries: [], page: 1, pageSize: 20, totalCount: 0 });
    const before = wallet.balance();

    store.ended();

    expect([before, wallet.balance()]).toEqual([20, null]);
  });

  it('given an unread count, when the sign-in ended, then it is zero here', () => {
    const notifications = TestBed.inject(NotificationsStore);
    notifications.set(3);

    store.ended();

    expect(notifications.unread()).toBe(0);
  });

  it('given signing out fails, when the API is unreachable, then the account stays', () => {
    store.signedIn(account());

    store.signOut().subscribe({ error: () => undefined });
    http.expectOne('/api/v1/auth/sign-out').error(new ProgressEvent('error'), { status: 0, statusText: 'Unknown Error' });

    expect(store.account()).not.toBeNull();
  });
});
