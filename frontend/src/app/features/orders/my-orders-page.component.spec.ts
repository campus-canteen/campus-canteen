import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { MyOrdersPageComponent } from './my-orders-page.component';
import { StudentIdentity } from '../../core/state/student-identity';
import { CanteenSettings, StudentOrder } from '../../core/models/api.models';
import { problem, settings, studentOrder } from '../../../testing/api-fakes';

describe('MyOrdersPageComponent', () => {
  let fixture: ComponentFixture<MyOrdersPageComponent>;
  let http: HttpTestingController;
  let studentId: string;
  const text = () => fixture.nativeElement.textContent as string;
  const cancelButtons = () =>
    (Array.from(fixture.nativeElement.querySelectorAll('button')) as HTMLButtonElement[]).filter(b => b.textContent!.includes('Cancel order'));

  function answerLoad(canteen: CanteenSettings, orders: StudentOrder[]): void {
    http.expectOne('/api/v1/canteen/settings').flush(canteen);
    http.expectOne(r => r.url === `/api/v1/students/${studentId}/orders`).flush({ items: orders, page: 1, pageSize: 20, totalCount: orders.length });
    fixture.detectChanges();
  }

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
    studentId = TestBed.inject(StudentIdentity).id;
    fixture = TestBed.createComponent(MyOrdersPageComponent);
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  it('given this browser\'s student has orders, when loaded, then each shows its day, window, lines and status', () => {
    answerLoad(settings(), [studentOrder({ menuDate: '2026-11-03', status: 'PickedUp' })]);

    expect(text()).toContain('Tue 3 Nov');
    expect(text()).toContain('12:15until 12:30');
    expect(text()).toContain('Tomato soup');
    expect(text()).toContain('2 × Tomato soup');
    expect(text()).toContain('Picked up');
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

  it('given the API refuses the cancel, when cancelling, then its message shows', () => {
    const order = studentOrder();
    answerLoad(settings(), [order]);
    const refusal = problem('Order.CancelWindowClosed', 422);

    cancelButtons()[0].click();
    http.expectOne(`/api/v1/orders/${order.id}/cancel`).flush(refusal.body, refusal.init);
    answerLoad(settings(), [order]);

    expect(text()).toContain('This order can no longer be cancelled');
  });

  it('given no orders, when loaded, then it says so', () => {
    answerLoad(settings(), []);

    expect(text()).toContain('You have no orders yet.');
  });
});
