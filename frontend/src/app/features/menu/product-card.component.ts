import { CurrencyPipe } from '@angular/common';
import { Component, computed, input, output, ChangeDetectionStrategy } from '@angular/core';
import { Product } from '../../core/models/api.models';
import { IconComponent } from '../../shared/icon.component';

@Component({
  selector: 'cc-product-card',
  standalone: true,
  imports: [CurrencyPipe, IconComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <article class="group overflow-hidden rounded-2xl bg-white shadow-card transition hover:-translate-y-1 hover:shadow-panel">
      <div class="relative h-44 overflow-hidden bg-gradient-to-br from-orange-100 via-amber-50 to-slate-100">
        <div class="absolute inset-0 opacity-50" style="background-image: radial-gradient(#ef6c43 1px, transparent 1px); background-size: 18px 18px"></div>
        <div class="absolute bottom-4 left-5 rounded-xl bg-white/80 px-3 py-1.5 text-xs font-bold uppercase tracking-wider text-brand backdrop-blur">{{ product().category }}</div>
        <div [class]="portionsLeft() === 0 ? soldOutBadge : leftBadge">{{ portionsLeft() === 0 ? 'Sold out' : portionsLeft() + ' left' }}</div>
        <span class="absolute right-5 top-5 text-5xl drop-shadow-sm">{{ emoji() }}</span>
      </div>
      <div class="p-5">
        <div class="flex items-start justify-between gap-3"><h3 class="font-bold text-ink">{{ product().name }}</h3><span class="whitespace-nowrap text-sm font-extrabold text-ink">{{ product().price | currency:'RON ':'symbol':'1.2-2' }}</span></div>
        <button (click)="add.emit()" [disabled]="!canAdd()" class="mt-5 flex h-11 w-full items-center justify-center gap-2 rounded-xl bg-brand text-sm font-bold text-white transition hover:bg-brand-dark active:scale-[.98] disabled:cursor-not-allowed disabled:bg-slate-200 disabled:text-slate-500">
          <cc-icon name="plus"></cc-icon>{{ buttonText() }}
        </button>
      </div>
    </article>
  `
})
export class ProductCardComponent {
  readonly product = input.required<Product>();
  readonly portionsLeft = input.required<number>();
  readonly inCart = input(0);
  readonly closed = input(false);
  readonly add = output<void>();
  readonly soldOutBadge = 'absolute bottom-4 right-5 rounded-xl bg-ink px-3 py-1.5 text-xs font-bold text-white';
  readonly leftBadge = 'absolute bottom-4 right-5 rounded-xl bg-white/80 px-3 py-1.5 text-xs font-bold text-ink backdrop-blur';
  readonly canAdd = computed(() => !this.closed() && this.inCart() < this.portionsLeft());
  readonly buttonText = computed(() =>
    this.closed() ? 'Ordering closed' : this.portionsLeft() === 0 ? 'Sold out' : this.canAdd() ? 'Add to cart' : 'All portions in your cart');

  emoji(): string {
    const category = this.product().category.toLowerCase();
    return category.includes('soup') ? '🍲' : category.includes('dessert') ? '🍰' : category.includes('drink') ? '🥤' : '🍛';
  }
}
