import { STRIPE_SCRIPT, openStripeFields } from './card-fields';

/** Stripe.js itself is never loaded here: a stand-in with the calls the adapter makes. */
describe('openStripeFields', () => {
  const checkout = { clientSecret: 'cs_test_1_secret', publishableKey: 'pk_test_1' };
  const page = window as unknown as { Stripe?: unknown };
  const script = () => document.head.querySelector<HTMLScriptElement>(`script[src="${STRIPE_SCRIPT}"]`);
  let host: HTMLElement;

  /** A Stripe whose element says `shows` once mounted. */
  const stripe = (shows: 'ready' | 'loaderror' = 'ready', loaded: 'success' | 'error' = 'success') => {
    const handlers: Record<string, (change?: { complete: boolean }) => void> = {};
    const confirm = vi.fn();
    const element = {
      on: (event: string, handler: (change?: { complete: boolean }) => void) => { handlers[event] = handler; },
      mount: vi.fn(() => handlers[shows]()),
      destroy: vi.fn()
    };
    const init = vi.fn((_options: { clientSecret: string; elementsOptions: { appearance: { variables: Record<string, string> } } }) => ({
      createPaymentElement: vi.fn(() => element),
      loadActions: () => Promise.resolve(loaded === 'success' ? { type: 'success', actions: { confirm } } : { type: 'error' })
    }));
    const factory = vi.fn(() => ({ initCheckoutElementsSdk: init }));
    return { factory, init, element, confirm, type: (complete: boolean) => handlers['change']({ complete }) };
  };

  beforeEach(() => { host = document.createElement('div'); });
  afterEach(() => {
    delete page.Stripe;
    script()?.remove();
    document.documentElement.removeAttribute('style');
  });

  it('given Stripe not loaded, when opening, then its own script is added and the fields use our key, language and theme', async () => {
    const fake = stripe();
    document.documentElement.style.setProperty('--surface', '28 32 37');

    const opening = openStripeFields(host, checkout);
    page.Stripe = fake.factory;
    script()!.dispatchEvent(new Event('load'));
    await opening;

    expect(fake.factory).toHaveBeenCalledWith('pk_test_1', { locale: 'en', developerTools: { assistant: { enabled: false } } });
    const options = fake.init.mock.calls[0][0];
    expect(options.clientSecret).toBe('cs_test_1_secret');
    expect(options.elementsOptions.appearance.variables['colorBackground']).toBe('rgb(28, 32, 37)');
    expect(fake.element.mount).toHaveBeenCalledWith(host);
  });

  it.each(['error', 'load'])('given a script that ends in "%s" without Stripe, when opening, then it rejects and the script is taken away', async event => {
    const opening = openStripeFields(host, checkout);
    script()!.dispatchEvent(new Event(event));

    await expect(opening).rejects.toThrow('could not be loaded');
    expect(script()).toBeNull();
  });

  it('given a card accepted, when confirming, then only the email is sent, with no redirect unless a bank needs one', async () => {
    const fake = stripe();
    page.Stripe = fake.factory;
    fake.confirm.mockResolvedValue({ type: 'success' });
    const fields = await openStripeFields(host, checkout);

    const refused = await fields.confirm('ana@example.com');
    fields.destroy();

    expect(refused).toBeNull();
    expect(fake.confirm).toHaveBeenCalledWith({ email: 'ana@example.com', redirect: 'if_required' });
    expect(fake.element.destroy).toHaveBeenCalledOnce();
    expect(script()).toBeNull();
  });

  it.each([
    ['a refused card, which the fields say', true, 'paymentFailed', ''],
    ['a card not finished, which the fields say', false, null, ''],
    ['a failed bank\'s check, which they do not', true, null, 'We are unable to authenticate your payment method.']
  ])('given %s, when confirming, then only what is not on the page yet is answered', async (_case, complete, code, expected) => {
    const fake = stripe();
    page.Stripe = fake.factory;
    fake.confirm.mockResolvedValue({ type: 'error', error: { message: 'We are unable to authenticate your payment method.', code } });
    const fields = await openStripeFields(host, checkout);
    fake.type(complete);

    expect(await fields.confirm('ana@example.com')).toBe(expected);
  });

  it.each([['loaderror', 'success'], ['ready', 'error']] as const)(
    'given the element says %s and the checkout %s, when opening, then it rejects and destroys the element', async (shows, loaded) => {
      const fake = stripe(shows, loaded);
      page.Stripe = fake.factory;

      await expect(openStripeFields(host, checkout)).rejects.toThrow('Stripe could not');
      expect(fake.element.destroy).toHaveBeenCalledOnce();
    });
});
