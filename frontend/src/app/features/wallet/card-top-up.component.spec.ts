import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Subject } from 'rxjs';
import { CardTopUpComponent, LEAVE_FOR } from './card-top-up.component';
import { CartStore } from '../../core/state/cart.store';
import { problem } from '../../../testing/api-fakes';

describe('CardTopUpComponent', () => {
  let fixture: ComponentFixture<CardTopUpComponent>;
  let http: HttpTestingController;
  let left: string[];
  const route = '/api/v1/me/wallet/card-top-ups';
  const page = () => fixture.nativeElement as HTMLElement;
  const input = () => page().querySelector<HTMLInputElement>('input[name="amount"]')!;
  const payButton = () => page().querySelector<HTMLButtonElement>('[data-card-pay]')!;
  const fieldError = () => page().querySelector('[data-field-error]')!.textContent!.trim();
  const settle = async () => { await fixture.whenStable(); fixture.detectChanges(); await fixture.whenStable(); };
  const type = async (value: string) => {
    input().value = value;
    input().dispatchEvent(new Event('input'));
    await settle();
  };

  beforeEach(async () => {
    left = [];
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: LEAVE_FOR, useValue: (url: string) => left.push(url) }]
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(CardTopUpComponent);
    await settle();
  });

  afterEach(() => http.verify());

  it('given an amount, when continuing, then the browser leaves for the page the API opened and the button waits', async () => {
    const empty = payButton().disabled;
    await type('50,50');
    payButton().click();
    const request = http.expectOne(route);
    request.flush({ checkoutUrl: 'https://checkout.stripe.com/c/pay/cs_test_1' });
    await settle();

    expect(empty).toBe(true);
    expect(request.request.body).toEqual({ amount: 50.5 });
    expect(left).toEqual(['https://checkout.stripe.com/c/pay/cs_test_1']);
    expect(payButton().disabled).toBe(true);
  });

  it('given a cart change still waiting, when continuing, then it is saved before the payment starts', async () => {
    const saved = new Subject<void>();
    vi.spyOn(TestBed.inject(CartStore), 'saveNow').mockReturnValue(saved);
    await type('50');

    payButton().click();
    http.expectNone(route);
    saved.next();

    http.expectOne(route).flush({ checkoutUrl: '/pay' });
    expect(left).toEqual(['/pay']);
  });

  it('given the page shown again by the browser\'s Back, when it appears, then the button works again', async () => {
    await type('50');
    payButton().click();
    http.expectOne(route).flush({ checkoutUrl: '/pay' });
    await settle();

    window.dispatchEvent(new Event('pageshow'));
    await settle();

    expect(payButton().disabled).toBe(false);
  });

  it('given text that is no number, when continuing, then the field says so and nothing is sent', async () => {
    await type('fifty');

    payButton().click();
    await settle();

    expect(fieldError()).toContain('Enter the amount as a number');
  });

  it('given an amount outside the range, when the API refuses, then its range is under the field', async () => {
    await type('5');
    payButton().click();
    const refused = problem('Wallet.InvalidTopUp', 400, 'A top-up is 10.00 to 500.00 RON, with at most 2 decimals.');
    http.expectOne(route).flush(refused.body, refused.init);
    await settle();

    expect(fieldError()).toContain('10.00\u00a0RON to 500.00\u00a0RON');
    expect(payButton().disabled).toBe(false);
    expect(left).toEqual([]);
  });

  it('given payments unavailable, when the API refuses, then the banner says to use the counter', async () => {
    await type('50');
    payButton().click();
    const refused = problem('Payment.Unavailable', 503);
    http.expectOne(route).flush(refused.body, refused.init);
    await settle();

    expect(page().querySelector('[role="alert"]')!.textContent).toContain('top up at the counter');
    expect(left).toEqual([]);
  });
});
