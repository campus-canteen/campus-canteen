import { Location } from '@angular/common';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { WalletPageComponent } from './wallet-page.component';
import { CardTopUpComponent } from './card-top-up.component';
import { By } from '@angular/platform-browser';
import { Wallet } from '../../core/models/api.models';
import { settings, wallet } from '../../../testing/api-fakes';

describe('WalletPageComponent, after a card payment', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<WalletPageComponent>;
  let replaced: string[];
  const page = () => fixture.nativeElement as HTMLElement;
  const isWallet = (r: { url: string }) => r.url === '/api/v1/me/wallet';
  const said = () => page().querySelector('[data-paid]')?.textContent?.trim();
  const balance = () => page().querySelector('[data-balance]')!.textContent;

  /** Opens the page, as the browser comes back from a bank's check with `?topUp=` when given, and answers its first read with 20 RON. */
  const comeBack = (topUp?: string) => {
    replaced = [];
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(), provideHttpClientTesting(), provideRouter([]),
        { provide: ActivatedRoute, useValue: { snapshot: { queryParamMap: convertToParamMap(topUp ? { topUp } : {}) } } }
      ]
    });
    vi.spyOn(TestBed.inject(Location), 'replaceState').mockImplementation(url => { replaced.push(url); });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(WalletPageComponent);
    fixture.detectChanges();
    http.expectOne('/api/v1/canteen/settings').flush(settings());
    http.expectOne(isWallet).flush(wallet({ totalCount: 21 }));
    fixture.detectChanges();
  };
  /** Two seconds later, the page's next read answered with `body`. */
  const readAgain = (body: Wallet) => {
    vi.advanceTimersByTime(2000);
    http.expectOne(isWallet).flush(body);
    fixture.detectChanges();
  };

  beforeEach(() => vi.useFakeTimers());
  afterEach(() => {
    // The real timers first: if verify throws, the fake ones would leak into the worker's next specs.
    vi.useRealTimers();
    http.verify();
  });

  it('given a paid checkout, when the credit arrives a moment later, then the balance follows and the reads stop', () => {
    comeBack('done');
    const message = said();

    readAgain(wallet());
    readAgain(wallet({ balance: 70 }));
    vi.advanceTimersByTime(20_000);

    expect(message).toBe('Payment done. Your balance shows it within seconds.');
    expect(replaced).toEqual(['/wallet']);
    expect(balance()).toContain('70.00');
  });

  it('given a credit that does not arrive, when reading again, then it stops after five reads', () => {
    comeBack('done');

    for (let read = 0; read < 5; read++) readAgain(wallet());
    vi.advanceTimersByTime(20_000);

    expect(balance()).toContain('20.00');
  });

  it('given a read that fails, when the next one answers, then the page keeps its wallet and then follows', () => {
    comeBack('done');
    vi.advanceTimersByTime(2000);
    http.expectOne(isWallet).flush(null, { status: 500, statusText: 'Server Error' });
    fixture.detectChanges();
    const kept = balance();

    readAgain(wallet({ balance: 70 }));

    expect(kept).toContain('20.00');
    expect(page().querySelector('[role="alert"]')).toBeNull();
    expect(balance()).toContain('70.00');
  });

  it('given an older page of the history open, when a read answers, then that page stays', () => {
    comeBack('done');
    page().querySelector<HTMLButtonElement>('[data-older]')!.click();
    http.expectOne('/api/v1/canteen/settings').flush(settings());
    http.expectOne(isWallet).flush(wallet({ page: 2, totalCount: 21 }));
    fixture.detectChanges();

    readAgain(wallet({ balance: 70 }));

    expect(page().textContent).toContain('Page 2 of 2');
  });

  /** The top-up's dialog closing with `outcome`. */
  const close = (outcome: 'paid' | 'unsure' | 'left') => {
    (fixture.debugElement.query(By.directive(CardTopUpComponent)).componentInstance as CardTopUpComponent).closed.emit(outcome);
    fixture.detectChanges();
  };

  it('given a payment in the dialog, when it closes as paid, then the page says so, follows the balance and forgets it at the next one', () => {
    comeBack();
    const before = said();

    close('paid');
    const after = said();
    readAgain(wallet({ balance: 70 }));
    (fixture.debugElement.query(By.directive(CardTopUpComponent)).componentInstance as CardTopUpComponent).started.emit();
    fixture.detectChanges();

    expect([before, after, said()]).toEqual([undefined, 'Payment done. Your balance shows it within seconds.', undefined]);
    expect(replaced).toEqual([]);
    expect(balance()).toContain('70.00');
  });

  it('given a dialog closed while paying, when the credit arrives, then the balance follows with nothing claimed', () => {
    comeBack();

    close('unsure');
    readAgain(wallet({ balance: 70 }));

    expect(said()).toBeUndefined();
    expect(balance()).toContain('70.00');
  });

  it('given a dialog left before paying, when it closes, then the balance is not read again', () => {
    comeBack();

    close('left');
    vi.advanceTimersByTime(20_000);

    expect(said()).toBeUndefined();
  });
});
