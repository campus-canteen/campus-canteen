import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { WalletPageComponent } from './wallet-page.component';
import { Wallet } from '../../core/models/api.models';
import { problem, settings, wallet, walletEntry } from '../../../testing/api-fakes';
import { cellWords, words } from '../../../testing/dom';

describe('WalletPageComponent', () => {
  let fixture: ComponentFixture<WalletPageComponent>;
  let http: HttpTestingController;
  const page = () => fixture.nativeElement as HTMLElement;
  const button = (selector: string) => page().querySelector<HTMLButtonElement>(selector)!;
  const rows = () => Array.from(page().querySelectorAll('[data-entries] tbody tr')).map(row => cellWords(row));

  /** Answers one read: the clock and the page of the wallet asked for. */
  const answer = async (body: Wallet) => {
    http.expectOne('/api/v1/canteen/settings').flush(settings());
    http.expectOne(r => r.url === '/api/v1/me/wallet' && r.params.get('page') === String(body.page)).flush(body);
    await fixture.whenStable();
    fixture.detectChanges();
  };

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(WalletPageComponent);
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  it('given the wallet not read yet, when shown, then it says it is loading', async () => {
    const before = page().textContent;

    await answer(wallet());

    expect(before).toContain('Loading your wallet…');
  });

  it('given every kind of entry, when shown, then each is a row with its canteen time and signed amount', async () => {
    await answer(wallet({
      balance: 7.5,
      entries: [
        walletEntry({ kind: 'Payout', amount: -5 }),
        walletEntry({ kind: 'Refund', amount: 12.5, orderId: 'order-1', menuDate: '2026-11-03' }),
        walletEntry({ kind: 'Charge', amount: -12.5, orderId: 'order-1', menuDate: '2026-11-03' }),
        walletEntry({ kind: 'TopUp', amount: 20 }),
        walletEntry({ kind: 'TopUp', amount: 50, byCard: true })
      ]
    }));

    expect(page().querySelector('[data-balance]')!.textContent).toContain('7.50 RON');
    expect(rows().map(([what, amount]) => [what.replace(/Mon,? 2 Nov, 09:15/, 'at 09:15'), amount])).toEqual([
      ['Paid out at the counter at 09:15', '−5.00 RON'],
      ['Refund at 09:15 Order for Tue 3 Nov', '+12.50 RON'],
      ['Order paid at 09:15 Order for Tue 3 Nov', '−12.50 RON'],
      ['Top-up at the counter at 09:15', '+20.00 RON'],
      ['Top-up by card at 09:15', '+50.00 RON']
    ]);
    expect(page().querySelectorAll('a[href="/orders/order-1"]').length).toBe(2);
  });

  it('given the wallet, when shown, then a link beside the balance goes to Spending', async () => {
    await answer(wallet());

    const link = page().querySelector<HTMLAnchorElement>('section[data-balance] a[data-spending-link]')!;
    expect(link.getAttribute('href')).toBe('/spending');
    expect(words(link)).toBe('See what you spent');
    expect(link.hasAttribute('aria-label')).toBe(false);
    expect(page().querySelectorAll('a[href="/spending"]').length).toBe(1);
  });

  // The end-to-end helpers find a navigation link by a part of its name (goTo): no other link may say those words.
  it('given the link to Spending, when named, then its name holds neither "Wallet" nor "My orders"', async () => {
    await answer(wallet());

    const name = words(page().querySelector('a[data-spending-link]')!);
    expect(name).not.toMatch(/wallet|my orders/i);
  });

  it('given no wallet yet, when shown, then the balance is 0 and the link to Spending stays beside it', async () => {
    await answer(wallet({ balance: 0, entries: [], totalCount: 0 }));

    expect(page().querySelector('section[data-balance] a[data-spending-link]')).not.toBeNull();
  });

  it('given no wallet yet, when shown, then the balance is 0 and the history says nothing moved', async () => {
    await answer(wallet({ balance: 0, entries: [], totalCount: 0 }));

    expect(page().querySelector('[data-balance]')!.textContent).toContain('0.00 RON');
    expect(page().textContent).toContain('No money has moved yet.');
    expect(page().querySelector('table')).toBeNull();
  });

  it('given one page of entries, when shown, then there is no paging', async () => {
    await answer(wallet());

    expect(page().querySelector('nav')).toBeNull();
  });

  it('given two pages, when Older and then Newer are pressed, then each page is read and the focus goes to the history', async () => {
    await answer(wallet({ totalCount: 21 }));
    const first = [button('[data-newer]').disabled, button('[data-older]').disabled];

    button('[data-older]').click();
    await answer(wallet({ page: 2, totalCount: 21 }));
    const second = [button('[data-newer]').disabled, button('[data-older]').disabled];
    const focused = document.activeElement!.id;
    button('[data-newer]').click();
    await answer(wallet({ totalCount: 21 }));

    expect([first, second]).toEqual([[true, false], [false, true]]);
    expect(focused).toBe('history-title');
    expect(page().textContent).toContain('Page 1 of 2');
  });

  it('given the API refuses, when loading, then its message shows', async () => {
    const refused = problem('Auth.Forbidden', 403);

    http.expectOne('/api/v1/canteen/settings').flush(settings());
    http.expectOne(r => r.url === '/api/v1/me/wallet').flush(refused.body, refused.init);
    await fixture.whenStable();

    expect(page().querySelector('[role="alert"]')!.textContent).toContain('Your account cannot do this.');
  });
});
