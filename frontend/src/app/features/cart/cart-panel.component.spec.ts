import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { CartPanelComponent } from './cart-panel.component';
import { CART_SAVE_DELAY_MS, CartStore } from '../../core/state/cart.store';
import { dish, slot, studentOrder } from '../../../testing/api-fakes';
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

  it('given a line of the ticket, when shown, then One less and One more are 44 px wide as well as high', () => {
    cart.add(dish({ name: 'Tomato soup' }));

    fixture.detectChanges();

    for (const label of ['One less Tomato soup', 'One more Tomato soup']) {
      const classes = fixture.nativeElement.querySelector(`[aria-label="${label}"]`).classList;
      expect(classes).toContain('w-11');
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
    expect(text()).not.toContain('until');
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

  describe('changing a placed order (R20)', () => {
    const soup = dish({ id: 'soup', name: 'Tomato soup' });
    const order = studentOrder({ id: '0195b000-0000-7000-8000-00000000abcd', menuDate: '2026-11-03', pickupStart: '12:00:00', lines: [{ menuItemId: 'soup', name: 'Tomato soup', quantity: 1, liked: null }] });

    beforeEach(() => cart.startChange(order, [soup]));

    it('given a change, when shown, then it names the order and its action saves', () => {
      fixture.detectChanges();

      expect(text()).toContain('Changing order #00ABCD');
      expect(buttonWith('Save changes').disabled).toBe(false);
      expect(buttons().some(b => b.textContent!.includes('Place pre-order'))).toBe(false);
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
