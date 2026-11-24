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
});
