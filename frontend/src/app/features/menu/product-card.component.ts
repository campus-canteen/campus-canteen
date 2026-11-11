import { CurrencyPipe } from '@angular/common';
import { Component, computed, input, output } from '@angular/core';
import { Product } from '../../core/models/api.models';
import { IconComponent } from '../../shared/icon.component';
import { DishArtComponent } from '../../shared/dish-art.component';

/**
 * One dish of the chosen menu day. The card fills its grid cell and keeps the button at the bottom, so a long dish name
 * never makes a row ragged. Portions left and "sold out" are hints from the API's numbers (R4); the API decides.
 */
@Component({
  selector: 'cc-product-card',
  imports: [CurrencyPipe, IconComponent, DishArtComponent],
  template: `
    <article class="flex h-full flex-col overflow-hidden rounded-2xl border-2 border-ink bg-white">
      <div class="relative h-36 border-b-2 border-ink">
        <cc-dish-art class="h-full" [id]="product().id" [category]="product().category"></cc-dish-art>
        <span [class]="portionsLeft() === 0 ? soldOutBadge : leftBadge">{{ portionsLeft() === 0 ? 'Sold out' : portionsLeft() + ' left' }}</span>
      </div>
      <div class="flex flex-1 flex-col p-5">
        <p class="text-xs font-semibold text-muted">{{ product().category }}</p>
        <div class="mb-5 mt-1 flex items-start justify-between gap-3">
          <h3 class="font-display text-lg font-bold leading-snug text-ink">{{ product().name }}</h3>
          <span class="whitespace-nowrap pt-0.5 text-sm font-semibold text-ink">{{ product().price | currency:'RON ':'symbol':'1.2-2' }}</span>
        </div>
        <button (click)="add.emit()" [disabled]="!canAdd()"
          class="mt-auto flex h-11 w-full items-center justify-center gap-2 rounded-full bg-tray text-sm font-semibold text-white transition hover:bg-tray-dark active:translate-y-px disabled:bg-tile disabled:text-muted disabled:ring-2 disabled:ring-inset disabled:ring-ink/15">
          @if (canAdd()) {<cc-icon name="plus"></cc-icon>}{{ buttonText() }}
        </button>
      </div>
    </article>
  `,
  styles: `:host { display:block; height:100%; }`
})
export class ProductCardComponent {
  readonly product = input.required<Product>();
  readonly portionsLeft = input.required<number>();
  readonly inCart = input(0);
  readonly closed = input(false);
  readonly add = output<void>();
  readonly soldOutBadge = 'absolute right-3 top-3 rounded-full border-2 border-ink bg-tomato px-3 py-1 text-xs font-semibold text-ink';
  readonly leftBadge = 'absolute right-3 top-3 rounded-full border-2 border-ink bg-white px-3 py-1 text-xs font-semibold text-ink';
  readonly canAdd = computed(() => !this.closed() && this.inCart() < this.portionsLeft());
  readonly buttonText = computed(() =>
    this.closed() ? 'Ordering closed' : this.portionsLeft() === 0 ? 'Sold out' : this.canAdd() ? 'Add to cart' : 'All portions in your cart');
}
