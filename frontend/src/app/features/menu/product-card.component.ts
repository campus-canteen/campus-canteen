import { Component, computed, input, output } from '@angular/core';
import { Product } from '../../core/models/api.models';
import { IconComponent } from '../../shared/icon.component';
import { PanComponent } from '../../shared/ui/pan.component';
import { ButtonComponent } from '../../shared/ui/button.component';

/**
 * One dish of the chosen menu day: a pan on the serving line (D43) with its add button. Portions left, "sold out" and
 * the share one order may hold are hints from the API's numbers (R4, R29); the API decides. While a placed order is
 * changed, `ownPortions` are the ones it already holds: the student may keep them, so they count on top of the portions
 * left.
 */
@Component({
  selector: 'cc-product-card',
  imports: [IconComponent, PanComponent, ButtonComponent],
  template: `
    <cc-pan #pan [name]="product().name" [category]="product().category" [price]="product().price" [left]="portionsLeft()" [total]="portionsTotal()"
      [description]="product().description" [allergens]="product().allergens">
      <button ccButton [variant]="canAdd() ? 'primary' : 'secondary'" (click)="add.emit()" [disabled]="!canAdd()" [attr.aria-describedby]="pan.nameId" class="w-full">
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
  /** The most one order may hold of this dish (R29), from the API. */
  readonly maxPerOrder = input.required<number>();
  readonly inCart = input(0);
  readonly ownPortions = input(0);
  readonly closed = input(false);
  readonly add = output<void>();
  private readonly available = computed(() => this.portionsLeft() + this.ownPortions());
  readonly canAdd = computed(() => !this.closed() && this.inCart() < Math.min(this.maxPerOrder(), this.available()));
  readonly buttonText = computed(() => {
    const max = this.maxPerOrder();
    if (this.closed()) return $localize`:@@dish.orderingClosed:Ordering closed`;
    if (this.canAdd()) return $localize`:@@dish.addToCart:Add to cart`;
    if (this.inCart() >= max && max < this.available()) return $localize`:@@dish.atMostPerOrder:At most ${max}:max: per order`;
    return this.inCart() > 0 ? $localize`:@@dish.allInCart:All portions in your cart` : $localize`:@@dish.soldOut:Sold out`;
  });
}
