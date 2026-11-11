import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { OrderConfirmationComponent } from './order-confirmation.component';
import { placedOrder, settings } from '../../../testing/api-fakes';

describe('OrderConfirmationComponent', () => {
  let fixture: ComponentFixture<OrderConfirmationComponent>;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(OrderConfirmationComponent);
  });

  afterEach(() => http.verify());

  it('given an order for a later day, when shown, then it names that day, the window and the API\'s cutoff', () => {
    fixture.componentRef.setInput('order', placedOrder({ menuDate: '2026-11-03', pickupStart: '12:15:00' }));
    fixture.detectChanges();

    http.expectOne('/api/v1/canteen/settings').flush(settings({ orderCutoffLocal: '11:30:00' }));
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent;
    expect(text).toContain('Pick it up Tue 3 Nov');
    expect(text).toContain('12:15');
    expect(text).toContain('until 11:30 on Tue 3 Nov');
  });

  it('given an order for the canteen\'s today, when shown, then it says today', () => {
    fixture.componentRef.setInput('order', placedOrder({ menuDate: '2026-11-02' }));
    fixture.detectChanges();

    http.expectOne('/api/v1/canteen/settings').flush(settings({ today: '2026-11-02' }));
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Pick it up today');
  });
});
