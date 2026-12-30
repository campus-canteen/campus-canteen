import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { CartPanelComponent } from './cart-panel.component';
import { CART_SAVE_DELAY_MS, CartStore } from '../../core/state/cart.store';
import { WalletStore } from '../../core/state/wallet.store';
import { dish, slot, studentOrder, wallet } from '../../../testing/api-fakes';
import { loadCart } from '../../../testing/cart';

describe('CartPanelComponent', () => {
  let fixture: ComponentFixture<CartPanelComponent>;
  let cart: CartStore;
  let http: HttpTestingController;
  const text = () => (fixture.nativeElement.textContent as string).replace(/\s+/g, ' ');
  const buttons = () => Array.from(fixture.nativeElement.querySelectorAll('button')) as HTMLButtonElement[];
  const buttonWith = (label: string) => buttons().find(b => b.textContent!.trim().startsWith(label))!;

  beforeEach(() => {
    // The cart saves CART_SAVE_DELAY_MS after a change (D60): the clock moves only when a spec moves it.
    vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] });
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(CartPanelComponent);
    cart = TestBed.inject(CartStore);
    loadCart(cart, http, '2026-11-03');
    fixture.componentRef.setInput('slots', [slot('12:00', { capacity: 2, booked: 2 }), slot('12:15', { capacity: 2, booked: 1 })]);
    fixture.componentRef.setInput('date', '2026-11-03');
  });

  afterEach(() => {
    vi.useRealTimers();
    http.verify();
  });

  it('given a cart the API could not save, when shown, then the ticket says so and keeps the dish', () => {
    cart.add(dish({ name: 'Tomato soup' }));
    vi.advanceTimersByTime(CART_SAVE_DELAY_MS);
    http.expectOne({ method: 'PUT', url: '/api/v1/cart' }).flush(null, { status: 500, statusText: 'Server Error' });

    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[data-sync-error]').textContent).toContain('Your ticket could not be saved');
    expect(text()).toContain('Tomato soup');
  });

  it('given a cart saved, when shown, then no save message shows', () => {
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[data-sync-error]')).toBeNull();
  });

  it('given an empty cart, when shown, then it says the ticket is empty and offers no checkout', () => {
    fixture.detectChanges();

    expect(text()).toContain('Your ticket is empty');
    expect(buttons().length).toBe(0);
  });

  it('given a later menu day, when shown, then the ticket names the lunch on that day', () => {
    fixture.detectChanges();

    expect(text()).toContain('Lunch on Tue 3 Nov');
  });

  it('given no menu day yet, when shown, then the ticket asks for a day', () => {
    fixture.componentRef.setInput('date', '');

    fixture.detectChanges();

    expect(text()).toContain('Choose a day');
  });

  it('given a deadline, when shown, then the cutoff line shows it', () => {
    fixture.componentRef.setInput('deadline', 'Orders close in 12 min, at 10:00.');

    fixture.detectChanges();

    expect(text()).toContain('Orders close in 12 min, at 10:00.');
  });

  it('given titled false (the ticket page), when shown, then its heading is kept for screen readers only', () => {
    fixture.componentRef.setInput('titled', false);

    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('h2').classList).toContain('sr-only');
  });

  it('given a new order, when shown, then the ticket says there is one per day and until when it can change', () => {
    cart.add(dish({ name: 'Tomato soup' }));
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[data-order-rule]').textContent).toBe('One order per day. You can change or cancel it in My orders until the cutoff.');
  });

  it('given no deadline yet, when shown, then no cutoff line shows', () => {
    fixture.detectChanges();

    expect(text()).not.toContain('Orders close');
  });

  it('given a dish in the cart, when shown, then a full window is disabled and shows the places left of the others', () => {
    cart.add(dish());

    fixture.detectChanges();

    expect(buttonWith('12:00').disabled).toBe(true);
    expect(buttonWith('12:00').textContent).toContain('Full');
    expect(buttonWith('12:15').textContent).toContain('1 left');
  });

  it('given a dish in the cart, when picking a window, then the cart keeps that window and it is pressed', () => {
    cart.add(dish());
    fixture.detectChanges();

    buttonWith('12:15').click();
    fixture.detectChanges();

    expect(cart.pickupStart()).toBe('12:15:00');
    expect(buttonWith('12:15').getAttribute('aria-pressed')).toBe('true');
  });

  it('given a dish in the cart, when using one more and one less, then the quantity follows', () => {
    cart.add(dish({ name: 'Tomato soup', portionsLeft: 5 }));
    fixture.detectChanges();

    (fixture.nativeElement.querySelector('[aria-label="One more Tomato soup"]') as HTMLButtonElement).click();
    expect(cart.count()).toBe(2);
    (fixture.nativeElement.querySelector('[aria-label="One less Tomato soup"]') as HTMLButtonElement).click();

    expect(cart.count()).toBe(1);
  });

  describe('the focus after One less', () => {
    const one = (name: string, more = false) =>
      fixture.nativeElement.querySelector(`[aria-label="One ${more ? 'more' : 'less'} ${name}"]`) as HTMLButtonElement;

    it('given two of a dish, when one is taken off, then the focus stays on the button', () => {
      const soup = dish({ id: 'soup', name: 'Tomato soup' });
      cart.add(soup);
      cart.add(soup);
      fixture.detectChanges();
      one('Tomato soup').focus();

      one('Tomato soup').click();
      fixture.detectChanges();

      expect(document.activeElement).toBe(one('Tomato soup'));
    });

    it('given two dishes, when the only portion of one is taken off, then the focus goes to the list’s first button, not to the page', () => {
      cart.add(dish({ id: 'soup', name: 'Tomato soup' }));
      cart.add(dish({ id: 'pasta', name: 'Pasta' }));
      fixture.detectChanges();
      one('Pasta').focus();

      one('Pasta').click();
      fixture.detectChanges();

      expect(one('Pasta')).toBeNull();
      expect(document.activeElement).toBe(one('Tomato soup'));
    });

    it('given one dish, when its only portion is taken off, then the ticket’s heading takes the focus', () => {
      cart.add(dish({ id: 'soup', name: 'Tomato soup' }));
      fixture.detectChanges();
      one('Tomato soup').focus();

      one('Tomato soup').click();
      fixture.detectChanges();

      const heading = fixture.nativeElement.querySelector('#ticket-title') as HTMLElement;
      expect(document.activeElement).toBe(heading);
      expect(heading.getAttribute('tabindex')).toBe('-1');
    });
  });

  it('given a line of the ticket, when shown, then One less and One more are as wide as a control is high', () => {
    cart.add(dish({ name: 'Tomato soup' }));

    fixture.detectChanges();

    for (const label of ['One less Tomato soup', 'One more Tomato soup']) {
      const classes = fixture.nativeElement.querySelector(`[aria-label="${label}"]`).classList;
      expect(classes).toContain('w-tap');
      expect(classes).toContain('h-tap');
    }
  });

  it('given the share of one order in the cart, when shown, then one more is disabled and a line says why (R29)', () => {
    const soup = dish({ name: 'Tomato soup', portionsLeft: 10, maxPerOrder: 2 });
    cart.add(soup);
    cart.add(soup);

    fixture.detectChanges();

    expect((fixture.nativeElement.querySelector('[aria-label="One more Tomato soup"]') as HTMLButtonElement).disabled).toBe(true);
    expect(fixture.nativeElement.querySelector('[data-share-limit]').textContent).toContain('One order takes at most 2 of this dish.');
  });

  it('given a dish below its share, when shown, then no share line shows', () => {
    cart.add(dish({ name: 'Tomato soup', portionsLeft: 10, maxPerOrder: 2 }));

    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[data-share-limit]')).toBeNull();
  });

  it('given no window picked, when shown, then Place pre-order is disabled', () => {
    cart.add(dish());

    fixture.detectChanges();

    expect(buttonWith('Place pre-order').disabled).toBe(true);
  });

  it('given a window picked, when shown, then the ticket sets its start large with its end and the total', () => {
    cart.add(dish());
    cart.choosePickup('12:15:00');

    fixture.detectChanges();

    expect(text()).toContain('12:15until 12:3012.50 RON');
  });

  it('given pinned (the ticket page) and a window picked, when shown, then the window, the total and Place pre-order are in the ticket bar', () => {
    cart.add(dish());
    cart.choosePickup('12:15:00');
    fixture.componentRef.setInput('pinned', true);

    fixture.detectChanges();

    const bar = fixture.nativeElement.querySelector('[data-ticket-bar]') as HTMLElement;
    expect(bar.classList).toContain('fixed');
    expect(bar.classList).toContain('lg:static');
    expect(bar.textContent!).toContain('12:15until 12:3012.50\u00a0RON');
    expect(bar.querySelector('button')!.textContent!.trim()).toBe('Place pre-order');
  });

  it('given not pinned (the menu\'s side panel), when shown, then there is no ticket bar', () => {
    cart.add(dish());
    cart.choosePickup('12:15:00');

    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[data-ticket-bar]')).toBeNull();
    expect(buttonWith('Place pre-order')).toBeDefined();
  });

  it('given every window full, when shown, then the ticket says so instead of a pickup time', () => {
    cart.add(dish());
    fixture.componentRef.setInput('slots', [slot('12:00', { capacity: 2, booked: 2 })]);

    fixture.detectChanges();

    expect(text()).toContain('Every pickup window is full');
    expect(text()).not.toMatch(/until \d/);
  });

  it('given a closed day, when shown, then Place pre-order is disabled even with a window picked', () => {
    cart.add(dish());
    cart.choosePickup('12:15:00');
    fixture.componentRef.setInput('closed', true);

    fixture.detectChanges();

    expect(buttonWith('Place pre-order').disabled).toBe(true);
  });

  it('given an order being placed, when shown, then the button says so and is disabled', () => {
    cart.add(dish());
    cart.choosePickup('12:15:00');
    fixture.componentRef.setInput('placing', true);

    fixture.detectChanges();

    expect(buttonWith('Placing…').disabled).toBe(true);
  });

  it('given a window picked, when clicking Place pre-order, then it emits checkout', () => {
    cart.add(dish());
    cart.choosePickup('12:15:00');
    let checkouts = 0;
    fixture.componentInstance.checkout.subscribe(() => checkouts++);
    fixture.detectChanges();

    buttonWith('Place pre-order').click();

    expect(checkouts).toBe(1);
  });

  describe('Pay with (R32, R33)', () => {
    const radio = (method: string) => fixture.nativeElement.querySelector(`[data-pay="${method}"] input`) as HTMLInputElement;
    const hint = () => fixture.nativeElement.querySelector('[data-wallet-hint]').textContent as string;
    const note = () => fixture.nativeElement.querySelector('[data-payment-note]').textContent as string;
    const readWallet = () => {
      TestBed.inject(WalletStore).load();
      return http.expectOne(r => r.url === '/api/v1/me/wallet');
    };
    const balance = (amount: number) => readWallet().flush(wallet({ balance: amount }));
    const soup = dish({ id: 'soup', price: 12.5 });
    const pie = dish({ id: 'pie', price: 10 });
    const soupLine = { menuItemId: 'soup', name: 'Soup', quantity: 2, liked: null, unitPrice: 12.5 };
    /** A ticket with one soup, 12.50 RON, and a window chosen. */
    const ticket = () => {
      loadCart(cart, http, '2026-11-04', [[soup, 1]], '12:15:00');
      fixture.detectChanges();
    };
    const changeWalletOrder = () =>
      cart.startChange(studentOrder({ payment: 'Wallet', total: 25, lines: [soupLine], pickupStart: '12:15:00' }), [soup, pie]);

    it('given enough in the wallet, when shown, then the counter is chosen and the wallet says what would be left', () => {
      balance(20);

      ticket();

      expect([radio('AtCounter').checked, radio('Wallet').checked, radio('Wallet').disabled]).toEqual([true, false, false]);
      expect(hint()).toBe('7.50\u00a0RON left after this order.');
    });

    it('given exactly enough in the wallet, when My wallet is chosen, then the order is paid from it', () => {
      balance(12.5);
      ticket();

      radio('Wallet').click();
      fixture.detectChanges();

      expect(cart.payment()).toBe('Wallet');
      expect(buttonWith('Place pre-order').disabled).toBe(false);
    });

    it('given too little in the wallet, when shown, then it is disabled with the reason and the order can still be placed', () => {
      balance(12.49);

      ticket();

      expect(radio('Wallet').disabled).toBe(true);
      expect(hint()).toContain('It holds 12.49\u00a0RON, not enough for this order.');
      expect(buttonWith('Place pre-order').disabled).toBe(false);
    });

    it('given the wallet chosen, when a dish makes the order cost more than it holds, then placing waits until the counter is chosen', () => {
      balance(20);
      ticket();
      radio('Wallet').click();
      cart.add(soup);
      fixture.detectChanges();
      const blocked = buttonWith('Place pre-order').disabled;

      radio('AtCounter').click();
      fixture.detectChanges();

      expect([blocked, buttonWith('Place pre-order').disabled]).toEqual([true, false]);
    });

    it('given the balance not read yet, then failing, when shown, then the wallet is disabled and says why', () => {
      const request = readWallet();
      ticket();
      const loading = hint();

      request.flush(null, { status: 500, statusText: 'Server Error' });
      fixture.detectChanges();

      expect(loading).toBe('Loading your balance…');
      expect(hint()).toContain('Your balance could not be loaded.');
      expect(radio('Wallet').disabled).toBe(true);
    });

    const changes: [string, () => void, number, string, boolean][] = [
      ['nothing yet', () => undefined, 5, 'The total stays the same.', false],
      ['a dish more', () => cart.add(pie), 15, 'Saving charges 10.00\u00a0RON more: 5.00\u00a0RON left.', false],
      ['a portion less', () => cart.decrement('soup'), 0, 'Saving gives 12.50\u00a0RON back: 12.50\u00a0RON in your wallet.', false],
      ['a dish more than the wallet holds', () => cart.add(pie), 5, 'not enough for the extra 10.00\u00a0RON', true]
    ];
    for (const [name, change, held, words, blocked] of changes) {
      it(`given a wallet order changed by ${name}, when shown, then it offers no choice and says what the wallet does`, () => {
        balance(held);
        changeWalletOrder();

        change();
        fixture.detectChanges();

        expect(fixture.nativeElement.querySelector('[data-pay-with]')).toBeNull();
        expect(note()).toContain(words);
        expect(buttonWith('Save changes').disabled).toBe(blocked);
      });
    }

    it('given a wallet order being changed, when the balance was not read, then Save changes stays: the API decides', () => {
      changeWalletOrder();

      fixture.detectChanges();

      expect(buttonWith('Save changes').disabled).toBe(false);
    });

    it('given an order paid at the counter being changed, when shown, then it says so', () => {
      cart.startChange(studentOrder({ lines: [soupLine] }), [soup]);

      fixture.detectChanges();

      expect(text()).toContain('Paid at the counter when you pick it up');
    });
  });

  describe('changing a placed order (R20)', () => {
    const soup = dish({ id: 'soup', name: 'Tomato soup' });
    const order = studentOrder({ id: '0195b000-0000-7000-8000-00000000abcd', menuDate: '2026-11-03', pickupStart: '12:00:00', lines: [{ menuItemId: 'soup', name: 'Tomato soup', quantity: 1, liked: null, unitPrice: 12.5 }] });

    beforeEach(() => cart.startChange(order, [soup]));

    it('given a change, when shown, then it names the order and its action saves', () => {
      fixture.detectChanges();

      expect(text()).toContain('Changing order #00ABCD');
      expect(buttonWith('Save changes').disabled).toBe(false);
      expect(buttons().some(b => b.textContent!.includes('Place pre-order'))).toBe(false);
      expect(fixture.nativeElement.querySelector('[data-order-rule]')).toBeNull();
    });

    it('given the order holds the last place of its window, when shown, then that window is not full for it', () => {
      fixture.detectChanges();

      const noon = buttons().find(b => b.textContent!.includes('12:00'))!;
      expect(noon.disabled).toBe(false);
      expect(noon.textContent).toContain('1 left');
    });

    it('given a change being saved, when shown, then the action reads Saving and Discard changes is disabled', () => {
      fixture.componentRef.setInput('placing', true);

      fixture.detectChanges();

      expect(buttonWith('Saving').disabled).toBe(true);
      expect(buttonWith('Discard changes').disabled).toBe(true);
    });

    it('given a change, when discarding it, then the ticket is empty and no longer changes the order', () => {
      fixture.detectChanges();

      buttonWith('Discard changes').click();
      fixture.detectChanges();

      expect(cart.changing()).toBeNull();
      expect(text()).toContain('Your ticket is empty');
    });
  });
});
