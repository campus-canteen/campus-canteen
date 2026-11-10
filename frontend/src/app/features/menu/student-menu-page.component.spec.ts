import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient, withXhr } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { StudentMenuPageComponent } from './student-menu-page.component';
import { StudentIdentity } from '../../core/state/student-identity';
import { CanteenSettings, DailyMenu, PlaceOrderResponse, Product } from '../../core/models/api.models';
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
    localStorage.clear();
    TestBed.configureTestingModule({ providers: [provideHttpClient(withXhr()), provideHttpClientTesting()] });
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

  it('given the API\'s cutoff, when loaded, then it shows that cutoff', () => {
    answerLoad(settings({ orderCutoffLocal: '23:59:00' }), [today], [soup]);

    expect(text()).toContain('23:59');
  });

  it('given today closed, when choosing today, then the closed notice shows and Add to cart is disabled', () => {
    answerLoad(settings({ todayOrdersClosed: true }), [today, tomorrow], [soup, pasta]);

    buttonWith('Today, Mon 2 Nov').click();
    fixture.detectChanges();

    expect(text()).toContain('Ordering for Today, Mon 2 Nov closed at 10:00');
    expect(buttonWith('Ordering closed').disabled).toBeTrue();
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

  it('given dishes in the cart, when placing the order, then it sends the student, the day, the first free window and the lines', () => {
    answerLoad(settings({ todayOrdersClosed: true }), [today, tomorrow], [soup, pasta]);
    let placed: PlaceOrderResponse | undefined;
    fixture.componentInstance.placed.subscribe(order => placed = order);
    buttons().filter(b => b.textContent!.includes('Add to cart'))[0].click();
    fixture.detectChanges();

    buttonWith('Place pre-order').click();

    const request = http.expectOne('/api/v1/orders');
    expect(request.request.body).toEqual({
      studentId: TestBed.inject(StudentIdentity).id,
      menuDate: '2026-11-03',
      pickupStart: '12:15:00',
      lines: [{ menuItemId: soup.id, quantity: 1 }]
    });
    const order = placedOrder();
    request.flush(order);
    expect(placed).toEqual(order);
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
