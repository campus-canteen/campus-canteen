import { Component, computed, inject, signal } from '@angular/core';
import { catchError, forkJoin, of } from 'rxjs';
import { HeaderComponent } from './features/header/header.component';
import { ProductCardComponent } from './features/menu/product-card.component';
import { CartPanelComponent } from './features/cart/cart-panel.component';
import { OrderConfirmationComponent } from './features/confirmation/order-confirmation.component';
import { MenuItemsApiService } from './core/api/menu-items-api.service';
import { DailyMenusApiService } from './core/api/daily-menus-api.service';
import { OrdersApiService } from './core/api/orders-api.service';
import { CartStore } from './core/state/cart.store';
import { DailyMenu, PlaceOrderResponse, Product } from './core/models/api.models';

@Component({
  selector: 'cc-root',
  standalone: true,
  imports: [HeaderComponent, ProductCardComponent, CartPanelComponent, OrderConfirmationComponent],
  template: `
    @if (confirmation(); as order) {
      <cc-header></cc-header><cc-order-confirmation [order]="order" (back)="reset()"></cc-order-confirmation>
    } @else {
      <cc-header (searchChange)="search.set($event)"></cc-header>
      <main class="mx-auto grid max-w-[1640px] grid-cols-[minmax(0,1fr)_390px] gap-12 px-12 py-10">
        <section>
          <div class="flex items-end justify-between"><div><p class="text-sm font-semibold text-brand">Menu for {{ menuDate() }}</p><h1 class="mt-2 text-4xl font-extrabold tracking-[-.03em] text-ink">What are you having today?</h1><p class="mt-3 text-sm text-muted">Freshly prepared, ready when you are.</p></div><div class="rounded-xl bg-white px-4 py-3 text-right shadow-card"><p class="text-xs text-muted">Order by</p><p class="mt-1 text-sm font-bold text-ink">10:00 AM</p></div></div>
          <div class="mt-10 flex items-center gap-3 overflow-hidden"><button (click)="category.set('All')" [class.bg-ink]="category() === 'All'" [class.text-white]="category() === 'All'" class="rounded-full bg-white px-5 py-3 text-sm font-bold text-muted shadow-sm transition hover:bg-ink hover:text-white">All dishes</button>@for (item of categories(); track item) {<button (click)="category.set(item)" [class.bg-ink]="category() === item" [class.text-white]="category() === item" class="rounded-full bg-white px-5 py-3 text-sm font-bold text-muted shadow-sm transition hover:bg-ink hover:text-white">{{ item }}</button>}</div>
          @if (error()) { <div class="mt-8 rounded-2xl border border-red-100 bg-red-50 p-5 text-sm text-red-700">{{ error() }}</div> }
          <div class="mt-8 grid grid-cols-3 gap-6">@for (product of filteredProducts(); track product.id) {<cc-product-card [product]="product" (add)="cart.add(product)"></cc-product-card>} @empty {<div class="col-span-3 rounded-2xl bg-white p-16 text-center text-muted">No dishes match your search.</div>}</div>
        </section>
        <cc-cart-panel (checkout)="placeOrder()"></cc-cart-panel>
      </main>
    }
  `
})
export class AppComponent {
  private readonly productsApi = inject(MenuItemsApiService);
  private readonly menusApi = inject(DailyMenusApiService);
  private readonly ordersApi = inject(OrdersApiService);
  readonly cart = inject(CartStore);
  readonly products = signal<Product[]>([]);
  readonly menu = signal<DailyMenu | null>(null);
  readonly menuDate = signal(new Date().toISOString().slice(0, 10));
  readonly category = signal('All');
  readonly search = signal('');
  readonly error = signal('');
  readonly confirmation = signal<PlaceOrderResponse | null>(null);
  readonly categories = computed(() => [...new Set(this.products().map(product => product.category))]);
  readonly filteredProducts = computed(() => this.products().filter(product => (this.category() === 'All' || product.category === this.category()) && product.name.toLowerCase().includes(this.search().toLowerCase())));

  constructor() {
    forkJoin({
      products: this.productsApi.getProducts(),
      menu: this.menusApi.getByDate(this.menuDate())
    }).pipe(
      catchError(() => {
        this.error.set('The menu could not be loaded. Check that the API is running and that today has a published menu.');
        return of({ products: { items: [] }, menu: null });
      })
    ).subscribe(response => {
      this.menu.set(response.menu);
      const availableIds = new Set(response.menu?.entries.map(entry => entry.menuItemId));
      this.products.set(response.products.items.filter(product => availableIds.size === 0 || availableIds.has(product.id)));
    });
  }

  placeOrder(): void {
    if (!this.cart.items().length) return;
    const pickupStart = '12:00:00';
    this.ordersApi.placeOrder({ studentId: '11111111-1111-1111-1111-111111111111', menuDate: this.menuDate(), pickupStart, lines: this.cart.items().map(item => ({ menuItemId: item.product.id, quantity: item.quantity })) })
      .subscribe({ next: order => { this.confirmation.set(order); this.cart.clear(); }, error: () => this.error.set('This order could not be placed. Please check availability and try again.') });
  }

  reset(): void { this.confirmation.set(null); this.error.set(''); }
}
