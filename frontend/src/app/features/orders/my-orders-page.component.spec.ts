import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { MyOrdersPageComponent } from './my-orders-page.component';
import { CanteenSettings, StudentOrder } from '../../core/models/api.models';
import { problem, settings, studentOrder } from '../../../testing/api-fakes';
import { words } from '../../../testing/dom';

describe('MyOrdersPageComponent', () => {
  let fixture: ComponentFixture<MyOrdersPageComponent>;
  let http: HttpTestingController;
  const text = () => fixture.nativeElement.textContent as string;
  const cancelButtons = () =>
    (Array.from(fixture.nativeElement.querySelectorAll('button')) as HTMLButtonElement[]).filter(b => b.textContent!.includes('Cancel order'));

  function answerLoad(canteen: CanteenSettings, orders: StudentOrder[]): void {
    http.expectOne('/api/v1/canteen/settings').flush(canteen);
    http.expectOne(r => r.url === '/api/v1/me/orders').flush({ items: orders, page: 1, pageSize: 20, totalCount: orders.length });
    fixture.detectChanges();
  }

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(MyOrdersPageComponent);
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  it('given the signed-in student has orders, when loaded, then each is a row with its day, window, lines and status', () => {
    answerLoad(settings(), [studentOrder({ menuDate: '2026-11-03', status: 'PickedUp' })]);

    const headers = Array.from(fixture.nativeElement.querySelectorAll('table[data-orders] th') as NodeListOf<HTMLElement>).map(words);
    const cells = Array.from(fixture.nativeElement.querySelectorAll('table[data-orders] tbody td') as NodeListOf<HTMLElement>).map(words);
    expect(headers).toEqual(['Day', 'Pickup', 'Dishes', 'Status', 'Actions']);
    expect(cells.slice(0, 4)).toEqual([expect.stringMatching(/^Tue 3 Nov Order #/), '12:15 to 12:30', '2 × Tomato soup', 'Picked up']);
    // As rendered (words() would add the space between the two times even if the page lost it).
    expect(fixture.nativeElement.querySelectorAll('table[data-orders] tbody td')[1].textContent.trim()).toBe('12:15 to 12:30');
  });

  it('given two orders, when loaded, then each is its own row in the API\'s order, newest first', () => {
    answerLoad(settings(), [studentOrder({ id: 'b', menuDate: '2026-11-04' }), studentOrder({ id: 'a', menuDate: '2026-11-03' })]);

    const rows = Array.from(fixture.nativeElement.querySelectorAll('table[data-orders] tbody tr') as NodeListOf<HTMLElement>);
    expect(rows.map(row => row.getAttribute('data-order-date'))).toEqual(['2026-11-04', '2026-11-03']);
  });

  it('given a placed order on an open day, when loaded, then it can be cancelled', () => {
    answerLoad(settings(), [studentOrder({ menuDate: '2026-11-03' })]);

    expect(cancelButtons().length).toBe(1);
  });

  it('given a placed order for today after the cutoff, when loaded, then it has no Cancel button', () => {
    answerLoad(settings({ todayOrdersClosed: true }), [studentOrder({ menuDate: '2026-11-02' })]);

    expect(cancelButtons().length).toBe(0);
  });

  it('given a cancelled order, when loaded, then it has no Cancel button', () => {
    answerLoad(settings(), [studentOrder({ status: 'Cancelled' })]);

    expect(cancelButtons().length).toBe(0);
  });

  it('given a placed order, when cancelling it, then it posts the cancel, says so and reloads', () => {
    const order = studentOrder();
    answerLoad(settings(), [order]);

    cancelButtons()[0].click();
    http.expectOne(`/api/v1/orders/${order.id}/cancel`).flush(null, { status: 204, statusText: 'No Content' });
    answerLoad(settings(), [{ ...order, status: 'Cancelled' }]);

    expect(text()).toContain('cancelled. Its portions went back to the menu.');
    expect(text()).toContain('Cancelled');
  });

  it('given an order paid from the wallet, when cancelled, then the message says its money went back', () => {
    const order = studentOrder({ payment: 'Wallet' });
    answerLoad(settings(), [order]);

    cancelButtons()[0].click();
    http.expectOne(`/api/v1/orders/${order.id}/cancel`).flush(null, { status: 204, statusText: 'No Content' });
    answerLoad(settings(), [{ ...order, status: 'Cancelled' }]);

    expect(text()).toContain('Its portions went back to the menu and its money to your wallet.');
  });

  it('given an order cancelled or a cancel refused, when the message shows, then it is a status or an alert in a polite region already in the page', () => {
    const order = studentOrder();
    answerLoad(settings(), [order]);
    const region = fixture.nativeElement.querySelector('[aria-live="polite"]') as HTMLElement;
    const before = region.textContent!.trim();
    const refusal = problem('Order.CancelWindowClosed', 422);

    cancelButtons()[0].click();
    http.expectOne(`/api/v1/orders/${order.id}/cancel`).flush(refusal.body, refusal.init);
    answerLoad(settings(), [order]);
    const alert = region.querySelector('[role="alert"]')?.textContent;
    cancelButtons()[0].click();
    http.expectOne(`/api/v1/orders/${order.id}/cancel`).flush(null, { status: 204, statusText: 'No Content' });
    answerLoad(settings(), [{ ...order, status: 'Cancelled' }]);

    expect(before).toBe('');
    expect(alert).toContain('This order can no longer be cancelled');
    expect(region.querySelector('[role="status"]')!.textContent).toContain('cancelled. Its portions went back to the menu.');
    expect(region.querySelector('[role="alert"]')).toBeNull();
  });

  it('given the API refuses the cancel, when cancelling, then its message shows', () => {
    const order = studentOrder();
    answerLoad(settings(), [order]);
    const refusal = problem('Order.CancelWindowClosed', 422);

    cancelButtons()[0].click();
    http.expectOne(`/api/v1/orders/${order.id}/cancel`).flush(refusal.body, refusal.init);
    answerLoad(settings(), [order]);

    expect(text()).toContain('This order can no longer be cancelled');
  });

  it('given a no-show order, when loaded, then its status reads No-show', () => {
    answerLoad(settings(), [studentOrder({ status: 'NoShow' })]);

    expect(words(fixture.nativeElement.querySelectorAll('table[data-orders] tbody td')[3])).toBe('No-show');
  });

  it('given the orders cannot be loaded, when opened, then the API\'s message shows and no empty state', () => {
    const error = problem('Server.Unexpected', 500, 'Something broke on the server.');

    http.expectOne('/api/v1/canteen/settings').flush(settings());
    http.expectOne(r => r.url === '/api/v1/me/orders').flush(error.body, error.init);
    fixture.detectChanges();

    expect(text()).toContain('Something broke on the server.');
    expect(text()).not.toContain('You have no orders yet.');
  });

  it('given no orders, when loaded, then it says so', () => {
    answerLoad(settings(), []);

    expect(text()).toContain('You have no orders yet.');
  });

  const changeLinks = () =>
    (Array.from(fixture.nativeElement.querySelectorAll('a')) as HTMLAnchorElement[]).filter(a => a.textContent!.includes('Change order'));

  it('given a placed order on an open day, when loaded, then Change order opens its day on the menu to change it', () => {
    const order = studentOrder({ menuDate: '2026-11-03' });

    answerLoad(settings(), [order]);

    expect(changeLinks().length).toBe(1);
    expect(changeLinks()[0].getAttribute('href')).toBe(`/?day=2026-11-03&change=${order.id}`);
  });

  it('given a placed order on a closed day, when loaded, then it cannot be changed', () => {
    answerLoad(settings({ todayOrdersClosed: true }), [studentOrder({ menuDate: '2026-11-02' })]);

    expect(changeLinks().length).toBe(0);
  });

  it('given a cancelled order, when loaded, then it cannot be changed', () => {
    answerLoad(settings(), [studentOrder({ menuDate: '2026-11-03', status: 'Cancelled' })]);

    expect(changeLinks().length).toBe(0);
  });

  describe('Order again (Sprint 9 item 1)', () => {
    const againLinks = () => Array.from(fixture.nativeElement.querySelectorAll('a[data-order-again]')) as HTMLAnchorElement[];

    it('given an order that can no longer change, when loaded, then it links to the menu to order it again', () => {
      answerLoad(settings(), [studentOrder({ id: 'past-order', menuDate: '2026-10-27', status: 'PickedUp' })]);

      expect(againLinks().map(link => [link.textContent?.trim(), link.getAttribute('href')])).toEqual([['Order again', '/?again=past-order']]);
    });

    it('given a placed order that can still change, when loaded, then it offers Change order, not Order again', () => {
      answerLoad(settings(), [studentOrder({ menuDate: '2026-11-03' })]);

      expect(againLinks().length).toBe(0);
    });

    it('given a cancelled order and a placed one after its cutoff, when loaded, then both can be ordered again', () => {
      answerLoad(settings({ todayOrdersClosed: true }), [
        studentOrder({ id: 'a', menuDate: '2026-11-03', status: 'Cancelled' }),
        studentOrder({ id: 'b', menuDate: '2026-11-02' })
      ]);

      expect(againLinks().map(link => link.getAttribute('href'))).toEqual(['/?again=a', '/?again=b']);
    });
  });
});
