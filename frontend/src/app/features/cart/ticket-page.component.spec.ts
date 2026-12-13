import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter, Router } from '@angular/router';
import { TicketPageComponent } from './ticket-page.component';
import { CART_KEY, CartStore } from '../../core/state/cart.store';
import { CanteenSettings, DailyMenu } from '../../core/models/api.models';
import { dish, entry, menu, placedOrder, problem, settings, slot, studentOrder, wallet } from '../../../testing/api-fakes';
import { WalletsApiService } from '../../core/api/wallets-api.service';
import { of } from 'rxjs';
import { answerCart, loadCart } from '../../../testing/cart';

/** The wallet's balance for the ticket's *Pay with* (D66), answered at once: the specs count every other request. */
const walletsApi = { getMyWallet: vi.fn(() => of(wallet({ balance: 20 }))) };

describe('TicketPageComponent', () => {
  let fixture: ComponentFixture<TicketPageComponent>;
  let http: HttpTestingController;
  let cart: CartStore;
  const soup = dish({ name: 'Tomato soup', price: 12.5 });
  const tomorrow = menu('2026-11-03', [entry(soup.id)], [slot('12:00', { capacity: 1, booked: 1 }), slot('12:15')]);
  const text = () => (fixture.nativeElement.textContent as string).replace(/\s+/g, ' ');
  const buttonWith = (label: string) => (Array.from(fixture.nativeElement.querySelectorAll('button')) as HTMLButtonElement[]).find(b => b.textContent!.trim().startsWith(label))!;

  /** Answers the page's loads: the canteen's clock, then the cart day's menu and the active dishes. */
  function answerLoad(canteen: CanteenSettings, menus: DailyMenu[]): void {
    http.expectOne('/api/v1/canteen/settings').flush(canteen);
    const range = http.expectOne(r => r.url === '/api/v1/daily-menus');
    expect(range.request.params.get('from')).toBe('2026-11-03');
    expect(range.request.params.get('to')).toBe('2026-11-03');
    range.flush({ items: menus });
    http.expectOne(r => r.url === '/api/v1/menu-items').flush({ items: [soup] });
    fixture.detectChanges();
  }

  function openWithSoup(): void {
    loadCart(cart, http, '2026-11-03', [[soup, 1]]);
    fixture = TestBed.createComponent(TicketPageComponent);
    fixture.detectChanges();
  }

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: WalletsApiService, useValue: walletsApi }] });
    http = TestBed.inject(HttpTestingController);
    cart = TestBed.inject(CartStore);
  });

  afterEach(() => http.verify());

  it('given an empty cart, when shown, then it says so, links to the menu and asks the API nothing', () => {
    fixture = TestBed.createComponent(TicketPageComponent);

    fixture.detectChanges();

    expect(text()).toContain('Your ticket is empty');
    expect(fixture.nativeElement.querySelector('a[href="/"]').textContent).toContain('Go to the menu');
  });

  it('given the cart day known but its saved cart not read yet (after a reload), when loaded, then it reads it and shows its dishes', () => {
    sessionStorage.setItem(CART_KEY, JSON.stringify({ items: [], date: '2026-11-03', pickup: '', change: null }));
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: WalletsApiService, useValue: walletsApi }] });
    http = TestBed.inject(HttpTestingController);
    cart = TestBed.inject(CartStore);
    fixture = TestBed.createComponent(TicketPageComponent);
    fixture.detectChanges();

    expect(text()).toContain('Loading the pickup windows…');
    answerLoad(settings(), [tomorrow]);
    answerCart(http, '2026-11-03', [{ menuItemId: soup.id, quantity: 2 }], '12:15:00');
    fixture.detectChanges();

    expect(text()).toContain('Tomato soup');
    expect(cart.count()).toBe(2);
    expect(cart.pickupStart()).toBe('12:15:00');
  });

  it('given the cart day with nothing saved, when loaded, then the ticket is empty', () => {
    loadCart(cart, http, '2026-11-03');
    fixture = TestBed.createComponent(TicketPageComponent);
    fixture.detectChanges();

    answerLoad(settings(), [tomorrow]);

    expect(text()).toContain('Your ticket is empty');
  });

  it('given dishes in the cart, while the windows load, then it says so', () => {
    openWithSoup();

    expect(text()).toContain('Loading the pickup windows…');

    answerLoad(settings(), [tomorrow]);
  });

  it('given dishes for a later day, when loaded, then it shows the day, its cutoff, the dishes and the first free window', () => {
    openWithSoup();

    answerLoad(settings(), [tomorrow]);

    expect(text()).toContain('Lunch on Tue 3 Nov');
    expect(text()).toContain('Orders close at 10:00 on Tue 3 Nov.');
    expect(text()).toContain('Tomato soup');
    expect(cart.pickupStart()).toBe('12:15:00');
    expect(fixture.nativeElement.querySelector('a[href="/?day=2026-11-03"]').textContent).toContain('Add more from the menu');
  });

  it('given dishes in the cart, when loaded, then Place pre-order is in the ticket bar pinned above the bottom bar', () => {
    openWithSoup();

    answerLoad(settings(), [tomorrow]);

    const bar = fixture.nativeElement.querySelector('[data-ticket-bar]') as HTMLElement;
    expect(bar.textContent).toContain('12:15');
    expect(bar.querySelector('button')!.textContent!.trim()).toBe('Place pre-order');
  });

  it('given the cart day is today and open, when loaded, then the cutoff counts down from the API\'s time', () => {
    openWithSoup();

    answerLoad(settings({ today: '2026-11-03', nowLocal: '09:48:00' }), [tomorrow]);

    expect(text()).toContain('Lunch today, Tue 3 Nov');
    expect(text()).toContain('Orders close in 12 min, at 10:00.');
  });

  it('given the cart day closed, when loaded, then it says ordering closed and Place pre-order is disabled', () => {
    openWithSoup();

    answerLoad(settings({ today: '2026-11-03', todayOrdersClosed: true }), [tomorrow]);

    expect(text()).toContain('Ordering closed at 10:00.');
    expect(buttonWith('Place pre-order').disabled).toBe(true);
  });

  it('given the cart day\'s menu is gone, when loaded, then it says so', () => {
    openWithSoup();

    answerLoad(settings(), []);

    expect(text()).toContain('The menu for Tue 3 Nov is no longer published.');
  });

  it('given the API fails, when loading, then its message shows', () => {
    openWithSoup();
    const error = problem('Server.Unexpected', 500, 'Something broke on the server.');

    http.expectOne('/api/v1/canteen/settings').flush(error.body, error.init);
    fixture.detectChanges();

    expect(text()).toContain('Something broke on the server.');
  });

  it('given a window, when placing the order, then it sends the cart and opens the order', () => {
    openWithSoup();
    answerLoad(settings(), [tomorrow]);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    buttonWith('Place pre-order').click();

    const request = http.expectOne('/api/v1/orders');
    expect(request.request.body).toEqual({ menuDate: '2026-11-03', pickupStart: '12:15:00', lines: [{ menuItemId: soup.id, quantity: 1 }], language: 'en', payment: 'AtCounter' });
    const order = placedOrder();
    request.flush(order);
    expect(navigate).toHaveBeenCalledWith(['/orders', order.id], { queryParams: { placed: 1 } });
    expect(cart.count()).toBe(0);
  });

  it('given the API refuses the order, when placing it, then its message shows and the windows and the balance are read again', () => {
    openWithSoup();
    answerLoad(settings(), [tomorrow]);
    const refusal = problem('PickupSlot.Full', 409);

    walletsApi.getMyWallet.mockClear();
    buttonWith('Place pre-order').click();
    http.expectOne('/api/v1/orders').flush(refusal.body, refusal.init);
    answerLoad(settings(), [tomorrow]);

    expect(text()).toContain('That pickup window just filled up. Choose another one.');
    expect(cart.count()).toBe(1);
    expect(walletsApi.getMyWallet).toHaveBeenCalledTimes(1);
  });

  it('given an order being changed, when saving, then it sends PUT and opens the order as changed', () => {
    cart.startChange(studentOrder({ id: 'order-1', menuDate: '2026-11-03', pickupStart: '12:15:00', lines: [{ menuItemId: soup.id, name: 'Tomato soup', quantity: 1, liked: null, unitPrice: 12.5 }] }), [soup]);
    fixture = TestBed.createComponent(TicketPageComponent);
    fixture.detectChanges();
    answerLoad(settings(), [tomorrow]);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    buttonWith('Save changes').click();

    const request = http.expectOne('/api/v1/orders/order-1');
    expect(request.request.method).toBe('PUT');
    request.flush(placedOrder({ id: 'order-1' }));
    expect(navigate).toHaveBeenCalledWith(['/orders', 'order-1'], { queryParams: { changed: 1 } });
  });

  it('given every dish taken off an order being changed, when shown, then the ticket stays to add one or discard', () => {
    cart.startChange(studentOrder({ menuDate: '2026-11-03', pickupStart: '12:15:00', lines: [{ menuItemId: soup.id, name: 'Tomato soup', quantity: 1, liked: null, unitPrice: 12.5 }] }), [soup]);
    cart.decrement(soup.id);
    fixture = TestBed.createComponent(TicketPageComponent);
    fixture.detectChanges();

    answerLoad(settings(), [tomorrow]);

    expect(text()).toContain('Every dish is off this order');
    expect(buttonWith('Discard changes').disabled).toBe(false);
  });
});
