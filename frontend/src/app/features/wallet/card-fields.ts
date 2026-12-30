import { InjectionToken } from '@angular/core';
import { CardCheckout } from '../../core/models/api.models';
import { activeLanguage } from '../../core/state/language.store';

/** Stripe's card fields on the page, for one checkout. */
export interface CardFields {
  /**
   * Pays. Null once paid, else what Stripe says is wrong, in the page's language, or '' when its own fields already say it
   * (a refused card, a number not finished). A failed bank's check or a wrong email they do not say.
   */
  confirm(email: string): Promise<string | null>;
  destroy(): void;
}

/** What this app uses of Stripe.js, which has no types of its own here. */
interface StripeElement {
  mount(host: HTMLElement): void;
  on(event: 'ready' | 'loaderror', handler: () => void): void;
  on(event: 'change', handler: (change: { complete: boolean }) => void): void;
  destroy(): void;
}
interface StripeActions {
  confirm(options: { email: string; redirect: 'if_required' }): Promise<{ type: 'success' } | { type: 'error'; error: { message: string; code: string | null } }>;
}
interface StripeCheckout {
  createPaymentElement(options: object): StripeElement;
  loadActions(): Promise<{ type: 'success'; actions: StripeActions } | { type: 'error' }>;
}
interface StripeJs {
  initCheckoutElementsSdk(options: { clientSecret: string; elementsOptions: { appearance: object } }): StripeCheckout;
}
type StripeFactory = (publishableKey: string, options: { locale: string; developerTools: { assistant: { enabled: boolean } } }) => StripeJs;

/** Stripe asks for its script from its own address, never bundled; *endive* is the API version Stripe.net speaks too. */
export const STRIPE_SCRIPT = 'https://js.stripe.com/endive/stripe.js';

/**
 * Shows Stripe's card fields for `checkout` in `host` (D81) and answers once they can be typed in; rejects when Stripe
 * cannot be reached. The fields are Stripe's own frames: this page never sees a card. A token, so specs need no Stripe.
 */
export const OPEN_CARD_FIELDS = new InjectionToken<(host: HTMLElement, checkout: CardCheckout) => Promise<CardFields>>(
  'OPEN_CARD_FIELDS', { providedIn: 'root', factory: () => openStripeFields });

export async function openStripeFields(host: HTMLElement, { clientSecret, publishableKey }: CardCheckout): Promise<CardFields> {
  // In test mode Stripe floats a helper button of its own over the page unless told not to.
  const stripe = (await loadStripe())(publishableKey ?? '', { locale: activeLanguage(), developerTools: { assistant: { enabled: false } } });
  const checkout = stripe.initCheckoutElementsSdk({ clientSecret, elementsOptions: { appearance: appearance() } });
  const element = checkout.createPaymentElement({ wallets: { applePay: 'never', googlePay: 'never', link: 'never' } });
  const shown = new Promise<void>((resolve, reject) => {
    element.on('ready', resolve);
    element.on('loaderror', () => reject(new Error('Stripe could not show its card fields.')));
  });
  let complete = false;
  element.on('change', change => { complete = change.complete; });
  element.mount(host);
  try {
    const [loaded] = await Promise.all([checkout.loadActions(), shown]);
    if (loaded.type === 'error') throw new Error('Stripe could not open the checkout.');
    return {
      confirm: async email => {
        // A card is paid here; a bank's check opens over the page.
        const result = await loaded.actions.confirm({ email, redirect: 'if_required' });
        if (result.type === 'success') return null;
        return result.error.code === 'paymentFailed' || !complete ? '' : result.error.message;
      },
      destroy: () => element.destroy()
    };
  } catch (error) {
    element.destroy();
    throw error;
  }
}

function stripeOnPage(): StripeFactory | undefined {
  return (window as unknown as { Stripe?: StripeFactory }).Stripe;
}

/** Adds Stripe's script the first time a card is asked for; one that failed is taken away, so the next try asks again. */
function loadStripe(): Promise<StripeFactory> {
  const ready = stripeOnPage();
  if (ready) return Promise.resolve(ready);
  return new Promise((resolve, reject) => {
    const script = document.createElement('script');
    script.src = STRIPE_SCRIPT;
    const fail = () => {
      script.remove();
      reject(new Error('Stripe.js could not be loaded.'));
    };
    script.onerror = fail;
    script.onload = () => {
      const stripe = stripeOnPage();
      if (stripe) resolve(stripe);
      else fail();
    };
    document.head.append(script);
  });
}

/** The fields in the page's theme: Stripe's frames cannot read its CSS variables, so their values are handed over. */
function appearance(): object {
  const styles = getComputedStyle(document.documentElement);
  const colour = (token: string) => `rgb(${styles.getPropertyValue(token).trim().split(/\s+/).join(', ')})`;
  return {
    theme: 'stripe',
    variables: {
      colorPrimary: colour('--action'), colorBackground: colour('--surface'), colorText: colour('--fg'),
      colorTextSecondary: colour('--fg-muted'), colorTextPlaceholder: colour('--fg-muted'), colorDanger: colour('--danger'),
      fontFamily: 'system-ui, sans-serif', borderRadius: '3px'
    },
    rules: {
      '.Input': { border: `1px solid ${colour('--rim-strong')}`, boxShadow: 'none', fontSize: styles.getPropertyValue('--text-control').trim() || '1rem' },
      '.Input:focus': { border: `1px solid ${colour('--fg')}`, boxShadow: `0 0 0 1px ${colour('--fg')}` },
      '.Input--invalid': { border: `1px solid ${colour('--danger')}`, boxShadow: 'none' },
      '.Label': { color: colour('--fg'), fontSize: '0.875rem', fontWeight: '600' }
    }
  };
}
