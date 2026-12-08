import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { OrderPageComponent } from './order-page.component';
import { CanteenSettings, StudentOrder } from '../../core/models/api.models';
import { problem, settings, studentOrder } from '../../../testing/api-fakes';
import { QR_MATRIX, QrMatrix } from '../../shared/ui/qr';

describe('OrderPageComponent', () => {
  let fixture: ComponentFixture<OrderPageComponent>;
  let http: HttpTestingController;
  const text = () => fixture.nativeElement.textContent as string;
  /** The texts the ticket asked a QR code for. */
  let codes: string[];

  function show(id: string, canteen: CanteenSettings, orders: StudentOrder[]): void {
    fixture.componentRef.setInput('id', id);
    fixture.detectChanges();
    http.expectOne('/api/v1/canteen/settings').flush(canteen);
    http.expectOne(r => r.url === '/api/v1/me/orders').flush({ items: orders, page: 1, pageSize: 20, totalCount: orders.length });
    fixture.detectChanges();
  }

  beforeEach(() => {
    codes = [];
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(), provideHttpClientTesting(), provideRouter([]),
        { provide: QR_MATRIX, useValue: (code: string) => { codes.push(code); return Promise.resolve<QrMatrix>({ size: 1, dark: [true] }); } }
      ]
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(OrderPageComponent);
  });

  afterEach(() => http.verify());

  it('given a placed order for a later day, when shown, then it names that day, the window and the API\'s cutoff', () => {
    const order = studentOrder({ menuDate: '2026-11-03', pickupStart: '12:15:00' });

    show(order.id, settings({ orderCutoffLocal: '11:30:00' }), [studentOrder(), order]);

    expect(text()).toContain('Lunch is on its way.');
    expect(text()).toContain('Pick it up on Tue 3 Nov');
    expect(text()).toContain('12:15');
    expect(text()).toContain('until 11:30 on Tue 3 Nov');
  });

  it('given a placed order, when shown, then the ticket carries a QR code of its id, named by its number, and says to show it at the counter', async () => {
    const order = studentOrder();

    show(order.id, settings(), [order]);
    await new Promise(resolve => setTimeout(resolve));
    fixture.detectChanges();

    expect(codes).toEqual([`campuscanteen:order:${order.id}`]);
    const qr = (fixture.nativeElement as HTMLElement).querySelector('[data-ticket-qr] svg')!;
    expect(qr.getAttribute('aria-label')).toBe(`QR code of order #${order.id.slice(-6).toUpperCase()}`);
    expect(text()).toContain('Show this code at the counter: staff scan it to find your order.');
  });

  for (const status of ['PickedUp', 'NoShow', 'Cancelled'] as const) {
    it(`given an order ${status}, when shown, then it has no QR code`, () => {
      const order = studentOrder({ status });

      show(order.id, settings(), [order]);

      expect((fixture.nativeElement as HTMLElement).querySelector('[data-ticket-qr]')).toBeNull();
      expect(codes).toEqual([]);
    });
  }

  it('given an order for the canteen\'s today, when shown, then it says today', () => {
    const order = studentOrder({ menuDate: '2026-11-02' });

    show(order.id, settings({ today: '2026-11-02' }), [order]);

    expect(text()).toContain('Pick it up today');
    expect(text()).toContain('until 10:00 today.');
    expect(text()).not.toContain('on today');
  });

  it('given a cancelled order, when shown, then it names its status and offers no cancel hint', () => {
    const order = studentOrder({ status: 'Cancelled' });

    show(order.id, settings(), [order]);

    expect(text()).toContain('Cancelled.');
    expect(text()).not.toContain('Lunch is on its way.');
    expect(text()).not.toContain('Changed your mind?');
  });

  it('given an order not collected, when shown, then it says so', () => {
    const order = studentOrder({ status: 'NoShow' });

    show(order.id, settings(), [order]);

    expect(text()).toContain('Not collected.');
  });

  it('given an id that is not among the student\'s orders, when shown, then it says the order was not found', () => {
    show('0195b000-0000-7000-8000-999999999999', settings(), [studentOrder()]);

    expect(text()).toContain('Order not found');
    expect(fixture.nativeElement.querySelector('a[href="/orders"]')).not.toBeNull();
  });

  it('given the orders cannot be loaded, when shown, then the API\'s message shows', () => {
    const error = problem('Server.Unexpected', 500, 'Something broke on the server.');
    fixture.componentRef.setInput('id', 'x');
    fixture.detectChanges();

    http.expectOne('/api/v1/canteen/settings').flush(settings());
    http.expectOne(r => r.url === '/api/v1/me/orders').flush(error.body, error.init);
    fixture.detectChanges();

    expect(text()).toContain('Something broke on the server.');
  });

  const changeLink = () =>
    (Array.from(fixture.nativeElement.querySelectorAll('a')) as HTMLAnchorElement[]).find(a => a.textContent!.includes('Change order'));

  it('given a placed order on an open day, when shown, then its dishes are listed and Change order opens it on the menu', () => {
    const order = studentOrder({ menuDate: '2026-11-03' });

    show(order.id, settings(), [order]);

    expect(text()).toContain('2 × Tomato soup');
    expect(text()).toContain('Change or cancel it until 10:00 on Tue 3 Nov');
    expect(changeLink()?.getAttribute('href')).toBe(`/?day=2026-11-03&change=${order.id}`);
  });

  it('given a change was just saved, when shown, then it says the order changed', () => {
    const order = studentOrder({ menuDate: '2026-11-03' });
    fixture.componentRef.setInput('changed', '1');

    show(order.id, settings(), [order]);

    expect(text()).toContain('Order changed.');
    expect(text()).not.toContain('Lunch is on its way.');
  });

  it('given a placed order whose day has closed, when shown, then it cannot be changed', () => {
    const order = studentOrder({ menuDate: '2026-11-02' });

    show(order.id, settings({ todayOrdersClosed: true }), [order]);

    expect(changeLink()).toBeUndefined();
  });

  it('given a picked-up order, when shown, then it cannot be changed', () => {
    const order = studentOrder({ menuDate: '2026-11-03', status: 'PickedUp' });

    show(order.id, settings(), [order]);

    expect(changeLink()).toBeUndefined();
  });

  const printed = () => fixture.nativeElement.querySelector('section').hasAttribute('data-printed') as boolean;
  const flags: [string, Record<string, unknown>, boolean][] = [
    ['just placed (?placed=1)', { placed: '1' }, true],
    ['just changed (?changed=1)', { changed: '1' }, true],
    ['opened from My orders', {}, false],
    ['opened with ?placed=0', { placed: '0' }, false]
  ];
  for (const [when, inputs, prints] of flags) {
    it(`given an order ${when}, when shown, then the ticket ${prints ? 'prints' : 'does not print'}`, () => {
      const order = studentOrder();
      for (const [name, value] of Object.entries(inputs)) fixture.componentRef.setInput(name, value);

      show(order.id, settings(), [order]);

      expect(printed()).toBe(prints);
    });
  }
});
