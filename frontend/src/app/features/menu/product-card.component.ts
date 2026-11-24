import { Component, computed, input, output } from '@angular/core';
import { Product } from '../../core/models/api.models';
import { IconComponent } from '../../shared/icon.component';
import { PanComponent } from '../../shared/ui/pan.component';
import { ButtonComponent } from '../../shared/ui/button.component';

/**
 * One dish of the chosen menu day: a pan on the serving line (D43) with its add button. Portions left and "sold out"
 * are hints from the API's numbers (R4); the API decides.
 */
@Component({
  selector: 'cc-product-card',
  imports: [IconComponent, PanComponent, ButtonComponent],
  template: `
    <cc-pan [name]="product().name" [category]="product().category" [price]="product().price" [left]="portionsLeft()" [total]="portionsTotal()">
      <button ccButton [variant]="canAdd() ? 'primary' : 'secondary'" (click)="add.emit()" [disabled]="!canAdd()" class="w-full">
        @if (canAdd()) {<cc-icon name="plus"></cc-icon>}{{ buttonText() }}
      </button>
    </cc-pan>
  `,
  host: { class: 'block h-full' }
})
export class ProductCardComponent {
  readonly product = input.required<Product>();
  readonly portionsLeft = input.required<number>();
  readonly portionsTotal = input.required<number>();
  readonly inCart = input(0);
  readonly closed = input(false);
  readonly add = output<void>();
  readonly canAdd = computed(() => !this.closed() && this.inCart() < this.portionsLeft());
  readonly buttonText = computed(() =>
    this.closed() ? 'Ordering closed' : this.portionsLeft() === 0 ? 'Sold out' : this.canAdd() ? 'Add to cart' : 'All portions in your cart');
}
