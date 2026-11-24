import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { TicketPageComponent } from './ticket-page.component';
import { CartStore } from '../../core/state/cart.store';
import { dish } from '../../../testing/api-fakes';

describe('TicketPageComponent', () => {
  let fixture: ComponentFixture<TicketPageComponent>;
  const text = () => (fixture.nativeElement.textContent as string).replace(/\s+/g, ' ');

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    fixture = TestBed.createComponent(TicketPageComponent);
  });

  it('given an empty cart, when shown, then it says so and links to the menu', () => {
    fixture.detectChanges();

    expect(text()).toContain('Your ticket is empty');
    expect(fixture.nativeElement.querySelector('a[href="/"]').textContent).toContain('Go to the menu');
  });

  it('given dishes in the cart, when shown, then it lists them with the day and the total', () => {
    const cart = TestBed.inject(CartStore);
    cart.forDate('2026-11-03');
    const soup = dish({ name: 'Tomato soup', price: 12.5 });
    cart.add(soup);
    cart.add(soup);

    fixture.detectChanges();

    expect(text()).toContain('Lunch on Tue 3 Nov');
    const line = Array.from(fixture.nativeElement.querySelectorAll('li span') as NodeListOf<HTMLElement>).map(span => span.textContent!.trim());
    expect(line).toEqual(['', 'Tomato soup', '2 ×', 'RON 12.50']);
    expect(text()).toContain('RON 25.00');
    expect(fixture.nativeElement.querySelector('a[href="/"]').textContent).toContain('Choose a pickup window on the menu');
  });
});
