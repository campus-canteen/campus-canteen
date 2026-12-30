import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { CardTopUpComponent } from './card-top-up.component';
import { CardFields, OPEN_CARD_FIELDS } from './card-fields';
import { problem } from '../../../testing/api-fakes';

describe('CardTopUpComponent', () => {
  let fixture: ComponentFixture<CardTopUpComponent>;
  let http: HttpTestingController;
  let closed: string[];
  let confirm: ReturnType<typeof vi.fn<CardFields['confirm']>>;
  let destroy: ReturnType<typeof vi.fn<CardFields['destroy']>>;
  let open: ReturnType<typeof vi.fn>;
  const route = '/api/v1/me/wallet/card-top-ups';
  const checkout = { clientSecret: 'cs_test_1_secret', publishableKey: 'pk_test_1' };
  const page = () => fixture.nativeElement as HTMLElement;
  const input = (name: string) => page().querySelector<HTMLInputElement>(`input[name="${name}"]`)!;
  const button = (selector: string) => page().querySelector<HTMLButtonElement>(selector)!;
  const dialog = () => page().querySelector('dialog')!;
  const fieldError = () => page().querySelector('[data-field-error]')!.textContent!.trim();
  const settle = async () => { for (let i = 0; i < 3; i++) { await fixture.whenStable(); fixture.detectChanges(); } };
  const type = async (name: string, value: string) => {
    input(name).value = value;
    input(name).dispatchEvent(new Event('input'));
    await settle();
  };
  /** Types 50.50 RON, continues, and answers with a checkout. */
  const openCheckout = async (answer: { clientSecret: string; publishableKey: string | null } = checkout) => {
    await type('amount', '50,50');
    button('[data-card-pay]').click();
    const request = http.expectOne(route);
    request.flush(answer);
    await settle();
    return request.request;
  };

  beforeEach(async () => {
    closed = [];
    confirm = vi.fn<CardFields['confirm']>().mockResolvedValue(null);
    destroy = vi.fn<CardFields['destroy']>();
    open = vi.fn().mockResolvedValue({ confirm, destroy });
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: OPEN_CARD_FIELDS, useValue: open }]
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(CardTopUpComponent);
    fixture.componentInstance.closed.subscribe(outcome => closed.push(outcome));
    await settle();
  });

  afterEach(() => http.verify());

  it('given an amount, when continuing, then a dialog names it and shows the card fields of the checkout the API opened', async () => {
    const empty = button('[data-card-pay]').disabled;

    const request = await openCheckout();

    expect(empty).toBe(true);
    expect(request.body).toEqual({ amount: 50.5 });
    expect(dialog().hasAttribute('open')).toBe(true);
    expect(dialog().querySelector('h2')!.textContent).toBe('Top up 50.50\u00a0RON');
    expect(open).toHaveBeenCalledWith(page().querySelector('[data-card-fields]'), checkout);
    expect(button('[data-card-confirm]').textContent).toContain('Pay 50.50\u00a0RON');
  });

  it('given a preset pressed, when typing another amount, then the preset is no longer the chosen one', async () => {
    button('[data-preset="50"]').click();
    await settle();
    const pressed = [input('amount').value, button('[data-preset="50"]').getAttribute('aria-pressed')];

    await type('amount', '55');

    expect(pressed).toEqual(['50', 'true']);
    expect(button('[data-preset="50"]').getAttribute('aria-pressed')).toBe('false');
  });

  it('given the card fields, when no email is typed, then paying waits for one', async () => {
    await openCheckout();
    const without = button('[data-card-confirm]').disabled;

    await type('email', 'ana@example.com');

    expect(without).toBe(true);
    expect(button('[data-card-confirm]').disabled).toBe(false);
  });

  it('given a card accepted, when paying, then the dialog closes as paid, the fields go and the amount is cleared', async () => {
    await openCheckout();
    await type('email', ' ana@example.com ');

    button('[data-card-confirm]').click();
    await settle();

    expect(confirm).toHaveBeenCalledWith('ana@example.com');
    expect(closed).toEqual(['paid']);
    expect(dialog().hasAttribute('open')).toBe(false);
    expect(destroy).toHaveBeenCalledOnce();
    expect(input('amount').value).toBe('');
  });

  it('given a card refused, which the fields say themselves, when paying, then no second message shows and the person can try again', async () => {
    confirm.mockResolvedValue('');
    await openCheckout();
    await type('email', 'ana@example.com');

    button('[data-card-confirm]').click();
    await settle();

    expect(dialog().querySelector('[role="alert"]')).toBeNull();
    expect(button('[data-card-confirm]').disabled).toBe(false);
    expect(closed).toEqual([]);
  });

  it('given a failed bank\'s check, when paying, then Stripe\'s words are shown and the person can try again', async () => {
    confirm.mockResolvedValue('We are unable to authenticate your payment method.');
    await openCheckout();
    await type('email', 'ana@example.com');

    button('[data-card-confirm]').click();
    await settle();

    expect(dialog().querySelector('[role="alert"]')!.textContent).toBe('We are unable to authenticate your payment method.');
    expect(button('[data-card-confirm]').disabled).toBe(false);
    expect(closed).toEqual([]);
  });

  it('given the connection lost, when paying, then it says to look at the balance first', async () => {
    confirm.mockRejectedValue(new Error('offline'));
    await openCheckout();
    await type('email', 'ana@example.com');

    button('[data-card-confirm]').click();
    await settle();

    expect(dialog().querySelector('[role="alert"]')!.textContent).toContain('Look at your balance before you try again.');
  });

  it('given the dialog closed before paying, when it closes, then nothing was sent and the amount stays', async () => {
    await openCheckout();

    button('[data-dialog-close]').click();
    await settle();

    expect(closed).toEqual(['left']);
    expect(confirm).not.toHaveBeenCalled();
    expect(input('amount').value).toBe('50,50');
  });

  it('given a payment on its way, when the dialog closes, then the outcome is unsure and the late answer changes nothing', async () => {
    let answer!: (refused: string | null) => void;
    confirm.mockReturnValue(new Promise(resolve => { answer = resolve; }));
    await openCheckout();
    await type('email', 'ana@example.com');
    button('[data-card-confirm]').click();
    await settle();
    const waiting = button('[data-card-confirm]').textContent;

    button('[data-dialog-close]').click();
    await settle();
    answer(null);
    await settle();

    expect(waiting).toContain('Paying');
    expect(closed).toEqual(['unsure']);
  });

  it('given Stripe out of reach, when the dialog opens, then it says nothing was paid and paying stays off', async () => {
    open.mockRejectedValue(new Error('no Stripe'));

    await openCheckout();
    await type('email', 'ana@example.com');

    expect(dialog().querySelector('[role="alert"]')!.textContent).toContain('The card fields could not be loaded.');
    expect(button('[data-card-confirm]').disabled).toBe(true);
  });

  it('given the dialog closed while the fields load, when they arrive, then they are taken away', async () => {
    let arrive!: (fields: CardFields) => void;
    open.mockReturnValue(new Promise<CardFields>(resolve => { arrive = resolve; }));
    await openCheckout();
    button('[data-dialog-close]').click();
    await settle();

    arrive({ confirm, destroy });
    await settle();

    expect(destroy).toHaveBeenCalledOnce();
  });

  it('given the fake provider, when paying, then no card or email is asked and its checkout is paid', async () => {
    await openCheckout({ clientSecret: 'cs_fake_1', publishableKey: null });
    const asked = [dialog().querySelector('[data-card-fake]') !== null, input('email')];

    button('[data-card-confirm]').click();
    http.expectOne('/api/v1/dev/checkout/cs_fake_1').flush(null, { status: 204, statusText: 'No Content' });
    await settle();

    expect(asked).toEqual([true, null]);
    expect(open).not.toHaveBeenCalled();
    expect(closed).toEqual(['paid']);
  });

  it('given text that is no number, when continuing, then the field says so and nothing is sent', async () => {
    await type('amount', 'fifty');

    button('[data-card-pay]').click();
    await settle();

    expect(fieldError()).toContain('Enter the amount as a number');
  });

  it('given an amount outside the range, when the API refuses, then its range is under the field', async () => {
    await type('amount', '5');
    button('[data-card-pay]').click();
    const refused = problem('Wallet.InvalidTopUp', 400, 'A top-up is 10.00 to 500.00 RON, with at most 2 decimals.');
    http.expectOne(route).flush(refused.body, refused.init);
    await settle();

    expect(fieldError()).toContain('10.00\u00a0RON to 500.00\u00a0RON');
    expect(button('[data-card-pay]').disabled).toBe(false);
    expect(dialog().hasAttribute('open')).toBe(false);
  });

  it('given payments unavailable, when the API refuses, then the banner says to use the counter', async () => {
    await type('amount', '50');
    button('[data-card-pay]').click();
    const refused = problem('Payment.Unavailable', 503);
    http.expectOne(route).flush(refused.body, refused.init);
    await settle();

    expect(page().querySelector('[role="alert"]')!.textContent).toContain('top up at the counter');
  });
});
