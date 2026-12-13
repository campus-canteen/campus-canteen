import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { WalletDeskComponent, WalletDeskMode, readAmount } from './wallet-desk.component';
import { problem, walletMove } from '../../../testing/api-fakes';

describe('WalletDeskComponent', () => {
  let fixture: ComponentFixture<WalletDeskComponent>;
  let http: HttpTestingController;
  const page = () => fixture.nativeElement as HTMLElement;
  const input = (name: string) => page().querySelector<HTMLInputElement>(`input[name="${name}"]`)!;
  const sendButton = () => page().querySelector<HTMLButtonElement>('[data-desk-send]')!;
  const fieldError = (name: string) => input(name).closest('cc-field')!.querySelector('[data-field-error]')!.textContent!.trim();
  const type = async (name: string, value: string) => {
    input(name).value = value;
    input(name).dispatchEvent(new Event('input'));
    await fixture.whenStable();
  };
  const open = async (mode: WalletDeskMode) => {
    fixture.componentRef.setInput('mode', mode);
    fixture.detectChanges();
    await fixture.whenStable();
  };
  const settle = async () => { await fixture.whenStable(); fixture.detectChanges(); await fixture.whenStable(); };
  /** A top-up of 20 RON typed and sent. */
  const sendTopUp = async () => {
    await open('topUp');
    await type('email', ' ana.pop@info.uaic.ro ');
    await type('amount', '20');
    sendButton().click();
    return http.expectOne('/api/v1/wallets/top-ups');
  };

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(WalletDeskComponent);
  });

  afterEach(() => http.verify());

  it('given an empty form, when an email and then an amount are typed, then Top up is enabled only with both', async () => {
    await open('topUp');
    const empty = sendButton().disabled;
    await type('email', 'ana.pop@info.uaic.ro');
    const half = sendButton().disabled;

    await type('amount', '20');

    expect([empty, half, sendButton().disabled]).toEqual([true, true, false]);
  });

  it('given a top-up, when saved, then it sends the email and amount, says the new balance and empties for the next student', async () => {
    const request = await sendTopUp();
    await fixture.whenStable();
    const waiting = sendButton().disabled;
    request.flush(walletMove({ amount: 20, balance: 45 }), { status: 201, statusText: 'Created' });
    await settle();

    expect(request.request.body).toEqual({ email: 'ana.pop@info.uaic.ro', amount: 20 });
    expect(waiting).toBe(true);
    expect(page().querySelector('[data-desk-done]')!.textContent).toBe(
      'Ana Pop (SYNTHETIC): 20.00 RON added. The wallet now holds 45.00 RON.');
    expect([input('email').value, input('amount').value]).toEqual(['', '']);
    expect(document.activeElement).toBe(input('email'));
  });

  it('given an amount that is not a number, when sent, then the field says so and nothing is sent', async () => {
    await open('topUp');
    await type('email', 'ana.pop@info.uaic.ro');
    await type('amount', 'twenty');

    sendButton().click();
    await settle();

    expect(fieldError('amount')).toContain('Enter the amount as a number');
  });

  it('given a payout, when saved, then it sends only the email and says how much cash to hand over', async () => {
    await open('payOut');
    await type('email', 'ana.pop@info.uaic.ro');

    sendButton().click();
    const request = http.expectOne('/api/v1/wallets/payouts');
    request.flush(walletMove({ amount: 45, balance: 0 }));
    await settle();

    expect(request.request.body).toEqual({ email: 'ana.pop@info.uaic.ro' });
    expect(input('amount')).toBeNull();
    expect(page().querySelector('[data-desk-done]')!.textContent).toBe('Hand 45.00 RON to Ana Pop (SYNTHETIC). The wallet is now empty.');
  });

  const refusals: [string, number, 'email' | 'amount', string][] = [
    ['Account.NotFound', 404, 'email', 'No student account has this email.'],
    ['Account.EmailInvalid', 400, 'email', 'Enter an email like name@example.com.'],
    ['Wallet.InvalidTopUp', 400, 'amount', 'Wallet.InvalidTopUp (detail from the API)']
  ];
  for (const [code, status, field, message] of refusals) {
    it(`given ${code}, when topping up, then the message is under the ${field} and what was typed stays`, async () => {
      const refused = problem(code, status);

      (await sendTopUp()).flush(refused.body, refused.init);
      await settle();

      expect(fieldError(field)).toContain(message);
      expect(input('amount').value).toBe('20');
    });
  }

  it('given an empty wallet, when paying out, then an alert says there is nothing to pay out', async () => {
    const refused = problem('Wallet.Empty', 422);
    await open('payOut');
    await type('email', 'ana.pop@info.uaic.ro');

    sendButton().click();
    http.expectOne('/api/v1/wallets/payouts').flush(refused.body, refused.init);
    await settle();

    expect(page().querySelector('[role="alert"]')!.textContent).toContain('nothing to pay out');
  });
});

describe('readAmount', () => {
  const cases: [string, number | null][] = [['20', 20], [' 12,50 ', 12.5], ['12.50', 12.5], ['', null], ['-5', null], ['1.000,50', null], ['1e3', null]];
  for (const [text, expected] of cases) {
    it(`given "${text}", when read, then it is ${expected}`, () => {
      expect(readAmount(text)).toBe(expected);
    });
  }
});
