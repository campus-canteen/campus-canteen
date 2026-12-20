import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ProductCardComponent } from './product-card.component';
import { product } from '../../../testing/api-fakes';

describe('ProductCardComponent', () => {
  let fixture: ComponentFixture<ProductCardComponent>;
  const button = () => fixture.nativeElement.querySelector('button') as HTMLButtonElement;

  beforeEach(() => {
    fixture = TestBed.createComponent(ProductCardComponent);
    fixture.componentRef.setInput('product', product({ name: 'Tomato soup', price: 12.5 }));
    fixture.componentRef.setInput('portionsLeft', 3);
    fixture.componentRef.setInput('portionsTotal', 10);
    // A share that never binds here, so the tests of the portions left (R4) see only the stock; the share's own are last.
    fixture.componentRef.setInput('maxPerOrder', 10);
  });

  it('given portions left, when shown, then it shows the dish, its price, the portions left and an enabled Add to cart', () => {
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent;
    expect(text).toContain('Tomato soup');
    expect(text).toContain('12.50');
    expect(text).toContain('3 left');
    expect(button().textContent).toContain('Add to cart');
    expect(button().disabled).toBe(false);
  });

  // Every pan's button reads Add to cart: a screen reader hears which dish from the pan's name (Sprint 7 item 5).
  it('given a dish, when shown, then its button is described by the dish\'s name', () => {
    fixture.detectChanges();

    const described = document.getElementById(button().getAttribute('aria-describedby')!);
    expect(described?.tagName).toBe('H3');
    expect(described?.textContent).toBe('Tomato soup');
  });

  it('given a dish with a description and allergens, when shown, then the pan shows both', () => {
    fixture.componentRef.setInput('product', product({ name: 'Tomato soup', description: 'With basil (SYNTHETIC)', allergens: ['Celery', 'Milk'] }));

    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[data-pan-description]').textContent.trim()).toBe('With basil (SYNTHETIC)');
    expect(fixture.nativeElement.querySelector('[data-pan-allergens]').textContent).toContain('Celery, Milk');
  });

  it('given no portions left, when shown, then the button says Sold out and is disabled', () => {
    fixture.componentRef.setInput('portionsLeft', 0);

    fixture.detectChanges();

    expect(button().textContent).toContain('Sold out');
    expect(button().disabled).toBe(true);
  });

  it('given every portion already in the cart, when shown, then the button is disabled', () => {
    fixture.componentRef.setInput('inCart', 3);

    fixture.detectChanges();

    expect(button().textContent).toContain('All portions in your cart');
    expect(button().disabled).toBe(true);
  });

  it('given a closed day, when shown, then the button says Ordering closed and is disabled', () => {
    fixture.componentRef.setInput('closed', true);

    fixture.detectChanges();

    expect(button().textContent).toContain('Ordering closed');
    expect(button().disabled).toBe(true);
  });

  it('given an open dish, when clicking Add to cart, then it emits add', () => {
    let added = 0;
    fixture.componentInstance.add.subscribe(() => added++);
    fixture.detectChanges();

    button().click();

    expect(added).toBe(1);
  });

  it('given no portions left but two held by the order being changed, when one is in the cart, then it may add the second back', () => {
    fixture.componentRef.setInput('portionsLeft', 0);
    fixture.componentRef.setInput('ownPortions', 2);
    fixture.componentRef.setInput('inCart', 1);

    fixture.detectChanges();

    expect(button().textContent).toContain('Add to cart');
    expect(button().disabled).toBe(false);
  });

  it('given every portion the order holds back in the cart and none left, when shown, then it says they are all in the cart', () => {
    fixture.componentRef.setInput('portionsLeft', 0);
    fixture.componentRef.setInput('ownPortions', 2);
    fixture.componentRef.setInput('inCart', 2);

    fixture.detectChanges();

    expect(button().textContent).toContain('All portions in your cart');
    expect(button().disabled).toBe(true);
  });

  it('given the share of one order in the cart and portions left over, when shown, then the button names the share and is disabled (R29)', () => {
    fixture.componentRef.setInput('maxPerOrder', 2);
    fixture.componentRef.setInput('inCart', 2);

    fixture.detectChanges();

    expect(button().textContent).toContain('At most 2 per order');
    expect(button().disabled).toBe(true);
  });

  it('given one portion below the share, when shown, then Add to cart stays enabled (R29)', () => {
    fixture.componentRef.setInput('maxPerOrder', 2);
    fixture.componentRef.setInput('inCart', 1);

    fixture.detectChanges();

    expect(button().textContent).toContain('Add to cart');
    expect(button().disabled).toBe(false);
  });

  it('given a share as large as the portions left, when they are all in the cart, then it says so rather than naming the share', () => {
    fixture.componentRef.setInput('maxPerOrder', 3);
    fixture.componentRef.setInput('inCart', 3);

    fixture.detectChanges();

    expect(button().textContent).toContain('All portions in your cart');
  });

  describe('the waitlist (R41, D70)', () => {
    const wait = () => fixture.nativeElement.querySelector('[data-wait]') as HTMLButtonElement | null;

    it('given portions left, when shown, then no waitlist is offered', () => {
      fixture.detectChanges();

      expect(wait()).toBeNull();
    });

    it('given a sold-out dish on an open day, when shown, then it offers Tell me when it’s back, unpressed, and says nothing is held', () => {
      fixture.componentRef.setInput('portionsLeft', 0);

      fixture.detectChanges();

      expect(wait()?.textContent).toContain('Tell me when it’s back');
      expect(wait()?.getAttribute('aria-pressed')).toBe('false');
      const note = document.getElementById(wait()!.getAttribute('aria-describedby')!.split(' ')[1]);
      expect(note?.textContent).toContain('No portion is held for you');
    });

    it('given a sold-out dish on a closed day, when shown, then no waitlist is offered', () => {
      fixture.componentRef.setInput('portionsLeft', 0);
      fixture.componentRef.setInput('closed', true);

      fixture.detectChanges();

      expect(wait()).toBeNull();
    });

    it('given a sold-out dish the order being changed holds, when shown, then no waitlist is offered', () => {
      fixture.componentRef.setInput('portionsLeft', 0);
      fixture.componentRef.setInput('ownPortions', 1);

      fixture.detectChanges();

      expect(wait()).toBeNull();
    });

    it('given the student waits, when shown, then the button is pressed and the note says so', () => {
      fixture.componentRef.setInput('portionsLeft', 0);
      fixture.componentRef.setInput('waiting', true);

      fixture.detectChanges();

      expect(wait()?.getAttribute('aria-pressed')).toBe('true');
      expect(fixture.nativeElement.querySelector('[data-wait-note]').textContent).toContain('You are on the list.');
    });

    it('given the button, when pressed, then it asks to toggle, and while busy it stays in place and ignores presses', () => {
      fixture.componentRef.setInput('portionsLeft', 0);
      let toggles = 0;
      fixture.componentInstance.toggleWait.subscribe(() => toggles++);
      fixture.detectChanges();

      wait()!.click();
      fixture.componentRef.setInput('waitBusy', true);
      fixture.detectChanges();
      wait()!.click();

      expect(toggles).toBe(1);
      expect(wait()?.getAttribute('aria-disabled')).toBe('true');
      expect(wait()?.disabled).toBe(false);
    });

    it('given a refusal, when shown, then it is an alert under the dish', () => {
      fixture.componentRef.setInput('portionsLeft', 0);
      fixture.componentRef.setInput('waitError', 'This dish has portions again: add it to your cart instead.');

      fixture.detectChanges();

      expect(fixture.nativeElement.querySelector('[data-wait-error]').getAttribute('role')).toBe('alert');
    });
  });
  describe('the star (R43)', () => {
    const star = () => fixture.nativeElement.querySelector('[data-star]') as HTMLButtonElement;

    it('given a dish not starred, when shown, then the star is unpressed, named Favourite and described by the dish', () => {
      fixture.detectChanges();

      expect(star().getAttribute('aria-pressed')).toBe('false');
      expect(star().textContent!.trim()).toBe('Favourite');
      expect(document.getElementById(star().getAttribute('aria-describedby')!)?.textContent).toContain('Tomato soup');
    });

    it('given a starred dish, when shown, then the star is pressed', () => {
      fixture.componentRef.setInput('starred', true);

      fixture.detectChanges();

      expect(star().getAttribute('aria-pressed')).toBe('true');
    });

    it('given a closed day, when shown, then the star is still offered', () => {
      fixture.componentRef.setInput('closed', true);

      fixture.detectChanges();

      expect(star().disabled).toBe(false);
    });

    it('given the star, when pressed, then it asks to toggle, and while busy it stays in place and ignores presses', () => {
      let toggles = 0;
      fixture.componentInstance.toggleStar.subscribe(() => toggles++);
      fixture.detectChanges();

      star().click();
      fixture.componentRef.setInput('starBusy', true);
      fixture.detectChanges();
      star().click();

      expect(toggles).toBe(1);
      expect(star().getAttribute('aria-disabled')).toBe('true');
      expect(star().disabled).toBe(false);
    });

    it('given a refusal, when shown, then it is an alert under the dish', () => {
      fixture.componentRef.setInput('starError', 'Your favourite could not be saved.');

      fixture.detectChanges();

      const alert = fixture.nativeElement.querySelector('[data-star-error]');
      expect(alert.getAttribute('role')).toBe('alert');
      expect(alert.textContent).toContain('Your favourite could not be saved.');
    });
  });
});
