import { ComponentFixture, TestBed } from '@angular/core/testing';
import { CartPanelComponent } from './cart-panel.component';
import { CartStore } from '../../core/state/cart.store';
import { dish, slot } from '../../../testing/api-fakes';

describe('CartPanelComponent', () => {
  let fixture: ComponentFixture<CartPanelComponent>;
  let cart: CartStore;
  const buttons = () => Array.from(fixture.nativeElement.querySelectorAll('button')) as HTMLButtonElement[];
  const buttonWith = (text: string) => buttons().find(b => b.textContent!.includes(text))!;

  beforeEach(() => {
    fixture = TestBed.createComponent(CartPanelComponent);
    cart = TestBed.inject(CartStore);
    cart.clear();
    fixture.componentRef.setInput('slots', [slot('12:00', { capacity: 2, booked: 2 }), slot('12:15', { capacity: 2, booked: 1 })]);
    fixture.componentRef.setInput('dateLabel', 'Tue 3 Nov');
  });

  it('given an empty cart, when shown, then it says the cart is empty and offers no checkout', () => {
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Your cart is empty');
    expect(buttons().length).toBe(0);
  });

  it('given a dish in the cart, when shown, then a full window is disabled and shows the places left of the others', () => {
    cart.add(dish());

    fixture.detectChanges();

    expect(buttonWith('12:00').disabled).toBeTrue();
    expect(buttonWith('12:00').textContent).toContain('full');
    expect(buttonWith('12:15').textContent).toContain('1 left');
  });

  it('given a dish in the cart, when picking a window, then it emits the window start', () => {
    cart.add(dish());
    let picked = '';
    fixture.componentInstance.slotChange.subscribe(start => picked = start);
    fixture.detectChanges();

    buttonWith('12:15').click();

    expect(picked).toBe('12:15:00');
  });

  it('given no window picked, when shown, then Place pre-order is disabled', () => {
    cart.add(dish());

    fixture.detectChanges();

    expect(buttonWith('Place pre-order').disabled).toBeTrue();
  });

  it('given a window picked, when clicking Place pre-order, then it emits checkout', () => {
    cart.add(dish());
    fixture.componentRef.setInput('selectedSlot', '12:15:00');
    let checkouts = 0;
    fixture.componentInstance.checkout.subscribe(() => checkouts++);
    fixture.detectChanges();

    buttonWith('Place pre-order').click();

    expect(checkouts).toBe(1);
  });
});
