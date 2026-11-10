import { Component, inject, input, output } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { CartStore } from '../../core/state/cart.store';
import { IconComponent } from '../../shared/icon.component';

@Component({
  selector: 'cc-cart-panel',
  standalone: true,
  imports: [CurrencyPipe, IconComponent],
  template: `
    <aside class="sticky top-8 rounded-2xl bg-white p-7 shadow-panel">
      <div class="flex items-center justify-between"><div><p class="text-xs font-bold uppercase tracking-[.16em] text-brand">Your order</p><h2 class="mt-1 text-2xl font-extrabold tracking-tight text-ink">Cart</h2></div><div class="grid h-9 min-w-9 place-items-center rounded-full bg-[#fff0ea] px-2 text-sm font-bold text-brand">{{ cart.count() }}</div></div>
      @if (cart.items().length === 0) {
        <div class="my-12 text-center"><div class="mx-auto grid h-16 w-16 place-items-center rounded-2xl bg-canvas text-slate-400"><cc-icon name="bag"></cc-icon></div><p class="mt-4 font-bold text-ink">Your cart is empty</p><p class="mt-1 text-sm leading-6 text-muted">Add something delicious<br>from today’s menu.</p></div>
      } @else {
        <div class="mt-7 space-y-5">
          @for (item of cart.items(); track item.product.id) {
            <div class="flex items-center gap-3"><div class="grid h-12 w-12 place-items-center rounded-xl bg-orange-50 text-2xl">🍛</div><div class="min-w-0 flex-1"><p class="truncate text-sm font-bold text-ink">{{ item.product.name }}</p><p class="mt-1 text-xs text-muted">{{ item.product.price | currency:'RON ':'symbol':'1.2-2' }}</p></div><div class="flex items-center gap-2 rounded-xl bg-canvas p-1"><button (click)="cart.decrement(item.product.id)" class="grid h-7 w-7 place-items-center rounded-lg text-muted hover:bg-white hover:text-ink"><cc-icon name="minus"></cc-icon></button><span class="w-4 text-center text-sm font-bold">{{ item.quantity }}</span><button (click)="cart.add(item.product)" class="grid h-7 w-7 place-items-center rounded-lg text-muted hover:bg-white hover:text-ink"><cc-icon name="plus"></cc-icon></button></div></div>
          }
        </div>
        <div class="my-7 h-px bg-slate-100"></div>
        <div class="flex items-center justify-between"><span class="text-sm text-muted">Subtotal</span><strong class="text-lg text-ink">{{ cart.total() | currency:'RON ':'symbol':'1.2-2' }}</strong></div>
        <button (click)="checkout.emit()" class="mt-6 h-14 w-full rounded-2xl bg-brand text-sm font-extrabold text-white shadow-lg shadow-brand/20 transition hover:bg-brand-dark active:scale-[.98]">Place pre-order <span class="ml-1">→</span></button>
        <p class="mt-3 text-center text-xs text-muted">Pickup today · 15 minute window</p>
      }
    </aside>
  `
})
export class CartPanelComponent {
  readonly cart = inject(CartStore);
  readonly checkout = output<void>();
}
