import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter, Router } from '@angular/router';
import { StudentMenuPageComponent } from './student-menu-page.component';
import { CanteenSettings, DailyMenu, Product } from '../../core/models/api.models';
import { CartStore } from '../../core/state/cart.store';
import { entry, menu, placedOrder, problem, product, settings, slot } from '../../../testing/api-fakes';

describe('StudentMenuPageComponent', () => {
  let fixture: ComponentFixture<StudentMenuPageComponent>;
  let http: HttpTestingController;
  const soup = product({ name: 'Tomato soup', category: 'Soup' });
  const pasta = product({ name: 'Pasta', category: 'Main' });
  const today = menu('2026-11-02', [entry(soup.id)]);
  const tomorrow = menu('2026-11-03', [entry(soup.id, { portionsLeft: 2 }), entry(pasta.id)], [slot('12:00', { capacity: 1, booked: 1 }), slot('12:15')]);

  const text = () => fixture.nativeElement.textContent as string;
  const buttons = () => Array.from(fixture.nativeElement.querySelectorAll('button')) as HTMLButtonElement[];
  const buttonWith = (label: string) => buttons().find(b => b.textContent!.includes(label))!;

  /** Answers the page's three loads: the canteen settings, then the menus and the active dishes. */
  function answerLoad(canteen: CanteenSettings, menus: DailyMenu[], products: Product[]): void {
    http.expectOne('/api/v1/canteen/settings').flush(canteen);
    http.expectOne(r => r.url === '/api/v1/daily-menus').flush({ items: menus });
    http.expectOne(r => r.url === '/api/v1/menu-items').flush({ items: products });
    fixture.detectChanges();
  }

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(StudentMenuPageComponent);
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  it('given the API settings, when loading, then it asks for the menus from the API\'s today to 14 days later', () => {
    http.expectOne('/api/v1/canteen/settings').flush(settings({ today: '2026-11-30' }));

    const range = http.expectOne(r => r.url === '/api/v1/daily-menus').request.params;
    expect(range.get('from')).toBe('2026-11-30');
    expect(range.get('to')).toBe('2026-12-14');
    http.expectOne(r => r.url === '/api/v1/menu-items').flush({ items: [] });
  });

  it('given today closed and a menu tomorrow, when loaded, then tomorrow is chosen and today is marked closed', () => {
    answerLoad(settings({ todayOrdersClosed: true }), [today, tomorrow], [soup, pasta]);

    expect(text()).toContain('Menu for Tue 3 Nov');
    expect(buttonWith('Today, Mon 2 Nov').textContent).toContain('closed');
    expect(text()).toContain('2 left');
  });

  it('given today open, when loaded, then the heading names today\'s menu', () => {
    answerLoad(settings(), [today, tomorrow], [soup, pasta]);

    expect(fixture.nativeElement.querySelector('h1').textContent).toContain('Today’s menu, Mon 2 Nov');
  });

  it('given the API\'s cutoff, when loaded, then it shows that cutoff', () => {
    answerLoad(settings({ orderCutoffLocal: '23:59:00' }), [today], [soup]);

    expect(text()).toContain('23:59');
  });

  it('given today closed, when choosing today, then the closed notice shows and Add to cart is disabled', () => {
    answerLoad(settings({ todayOrdersClosed: true }), [today, tomorrow], [soup, pasta]);

    buttonWith('Today, Mon 2 Nov').click();
    fixture.detectChanges();

    expect(text()).toContain('Ordering closed at 10:00. You can still look, or pick a later day.');
    expect(buttonWith('Ordering closed').disabled).toBe(true);
  });

  it('given no menu published, when loaded, then it says so', () => {
    answerLoad(settings(), [], [soup]);

    expect(text()).toContain('No menu published yet');
  });

  it('given the settings cannot be loaded, when loading, then the API\'s message shows', () => {
    const error = problem('Server.Unexpected', 500, 'Something broke on the server.');

    http.expectOne('/api/v1/canteen/settings').flush(error.body, error.init);
    fixture.detectChanges();

    expect(text()).toContain('Something broke on the server.');
  });

  it('given dishes in the cart, when placing the order, then it sends the day, the first free window and the lines and opens the order', () => {
    answerLoad(settings({ todayOrdersClosed: true }), [today, tomorrow], [soup, pasta]);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    buttons().filter(b => b.textContent!.includes('Add to cart'))[0].click();
    fixture.detectChanges();

    buttonWith('Place pre-order').click();

    const request = http.expectOne('/api/v1/orders');
    expect(request.request.body).toEqual({
      menuDate: '2026-11-03',
      pickupStart: '12:15:00',
      lines: [{ menuItemId: soup.id, quantity: 1 }]
    });
    const order = placedOrder();
    request.flush(order);
    expect(navigate).toHaveBeenCalledWith(['/orders', order.id]);
    expect(TestBed.inject(CartStore).count()).toBe(0);
  });

  it('given dishes in the cart for a later day, when the page is shown again, then that day and its dishes are kept', () => {
    answerLoad(settings(), [today, tomorrow], [soup, pasta]);
    buttonWith('Tue 3 Nov').click();
    fixture.detectChanges();
    buttons().filter(b => b.textContent!.includes('Add to cart'))[0].click();

    fixture = TestBed.createComponent(StudentMenuPageComponent);
    fixture.detectChanges();
    answerLoad(settings(), [today, tomorrow], [soup, pasta]);

    expect(text()).toContain('Menu for Tue 3 Nov');
    expect(TestBed.inject(CartStore).count()).toBe(1);
  });

  it('given a menu with dishes of several categories, when loaded, then they show as the serving line: soup, main, side, dessert, each by name', () => {
    const dessert = product({ id: 'd', name: 'Papanasi', category: 'Dessert' });
    const side = product({ id: 's', name: 'Rice', category: 'Side' });
    const beans = product({ id: 'b', name: 'Beans', category: 'Main' });
    answerLoad(settings(), [menu('2026-11-02', [entry(dessert.id), entry(pasta.id), entry(side.id), entry(soup.id), entry(beans.id)])], [soup, pasta, side, dessert, beans]);

    const headings = Array.from(fixture.nativeElement.querySelectorAll('h2') as NodeListOf<HTMLElement>).map(h => h.textContent!.replace(/\s+/g, ' ').trim());
    const names = Array.from(fixture.nativeElement.querySelectorAll('cc-product-card h3') as NodeListOf<HTMLElement>).map(h => h.textContent!.trim());
    expect(headings.filter(h => h !== 'Your ticket')).toEqual(['Soup 1', 'Main 2', 'Side 1', 'Dessert 1']);
    expect(names).toEqual(['Tomato soup', 'Beans', 'Pasta', 'Rice', 'Papanasi']);
  });

  it('given today open, when loaded, then the cutoff line counts down from the API\'s time', () => {
    answerLoad(settings({ nowLocal: '08:55:00' }), [today], [soup]);

    expect(text()).toContain('Orders close in 1 h 5 min, at 10:00.');
  });

  it('given a later day chosen, when shown, then the cutoff line names that day\'s cutoff', () => {
    answerLoad(settings(), [today, tomorrow], [soup, pasta]);

    buttonWith('Tue 3 Nov').click();
    fixture.detectChanges();

    expect(text()).toContain('Orders close at 10:00 on Tue 3 Nov.');
  });

  it('given ?day= from the week page, when loaded, then that day is chosen even though an earlier one is open', () => {
    answerLoad(settings(), [today, tomorrow], [soup, pasta]);
    fixture = TestBed.createComponent(StudentMenuPageComponent);

    fixture.componentRef.setInput('day', '2026-11-03');
    fixture.detectChanges();
    answerLoad(settings(), [today, tomorrow], [soup, pasta]);

    expect(text()).toContain('Menu for Tue 3 Nov');
  });

  it('given the menus still loading, when shown, then it says so', () => {
    expect(text()).toContain('Loading the menus…');

    answerLoad(settings(), [today], [soup]);
  });

  it('given an empty cart, when loaded, then no ticket bar shows; given a dish added, then the bar links to the ticket with the count and total', () => {
    answerLoad(settings(), [today], [soup]);
    expect(fixture.nativeElement.querySelector('a[href="/ticket"]')).toBeNull();

    buttonWith('Add to cart').click();
    fixture.detectChanges();

    const bar: HTMLAnchorElement = fixture.nativeElement.querySelector('a[href="/ticket"]');
    expect(bar.textContent!.replace(/\s+/g, ' ')).toContain('Ticket, 1 dishRON 12.50');
  });

  it('given a search that matches nothing, when typing, then it says no dish matches', () => {
    answerLoad(settings(), [today], [soup]);

    fixture.componentInstance.search.set('zzz');
    fixture.detectChanges();

    expect(text()).toContain('No dish on this menu matches “zzz”.');
  });

  it('given a search, when typing a dish name, then only the matching dishes show', () => {
    answerLoad(settings({ todayOrdersClosed: true }), [today, tomorrow], [soup, pasta]);

    fixture.componentInstance.search.set('pas');
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelectorAll('cc-product-card').length).toBe(1);
    expect(text()).toContain('Pasta');
  });

  it('given the API refuses the order, when placing it, then its message shows and the menus reload', () => {
    answerLoad(settings({ todayOrdersClosed: true }), [today, tomorrow], [soup, pasta]);
    buttons().filter(b => b.textContent!.includes('Add to cart'))[0].click();
    fixture.detectChanges();
    const refusal = problem('Order.AlreadyExists', 409);

    buttonWith('Place pre-order').click();
    http.expectOne('/api/v1/orders').flush(refusal.body, refusal.init);
    answerLoad(settings({ todayOrdersClosed: true }), [today, tomorrow], [soup, pasta]);

    expect(text()).toContain('You already have an order for this day.');
    expect(text()).toContain('Menu for Tue 3 Nov');
  });
});
