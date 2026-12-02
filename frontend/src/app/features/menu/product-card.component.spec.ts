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
});
