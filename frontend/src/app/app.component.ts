import { Component, computed, inject, signal } from '@angular/core';
import { catchError, of } from 'rxjs';
import { HeaderComponent } from './features/header/header.component';
import { ProductCardComponent } from './features/menu/product-card.component';
import { CartPanelComponent } from './features/cart/cart-panel.component';
import { OrderConfirmationComponent } from './features/confirmation/order-confirmation.component';
import { PublisherPageComponent } from './features/publisher/publisher-page.component';
import { MyOrdersPageComponent } from './features/orders/my-orders-page.component';
import { MenuItemsApiService } from './core/api/menu-items-api.service';
import { DailyMenusApiService } from './core/api/daily-menus-api.service';
import { OrdersApiService } from './core/api/orders-api.service';
import { CartStore } from './core/state/cart.store';
import { DailyMenu, PlaceOrderResponse, Product } from './core/models/api.models';
import { HttpErrorResponse } from '@angular/common/http';

@Component({
  selector: 'cc-root',
  standalone: true,
  imports: [HeaderComponent, ProductCardComponent, CartPanelComponent, OrderConfirmationComponent, PublisherPageComponent, MyOrdersPageComponent],
  template: `
    @if (confirmation(); as order) {
      <cc-header [role]="role()" (roleChange)="role.set($event)"></cc-header><cc-order-confirmation [order]="order" (back)="reset()"></cc-order-confirmation>
    } @else {
      <cc-header [role]="role()" [placeholder]="role() === 'Publisher' ? 'Search all menu items...' : 'Search today’s menu...'" (roleChange)="role.set($event)" (myOrders)="showOrders()" (searchChange)="search.set($event)"></cc-header>
      @if (role() === 'Publisher') {
        <cc-publisher-page [searchText]="search()"></cc-publisher-page>
      } @else if (ordersVisible()) {
        <cc-my-orders-page (back)="ordersVisible.set(false)"></cc-my-orders-page>
      } @else {
      <main class="mx-auto grid max-w-[1640px] grid-cols-[minmax(0,1fr)_390px] gap-12 px-12 py-10">
        <section>
          <div class="flex items-end justify-between"><div><p class="text-sm font-semibold text-brand">Menu for {{ menuDate() }}</p><h1 class="mt-2 text-4xl font-extrabold tracking-[-.03em] text-ink">What are you having today?</h1><p class="mt-3 text-sm text-muted">Freshly prepared, ready when you are.</p></div><div class="rounded-2xl border-2 border-brand/20 bg-orange-50 px-7 py-5 text-right shadow-card"><p class="text-xs font-extrabold uppercase tracking-[.16em] text-brand">Ordering closes at</p><p class="mt-1 text-3xl font-black text-ink">10:00 <span class="text-base font-extrabold text-brand">AM</span></p><p class="mt-1 text-xs font-semibold text-muted">Same-day pre-orders only</p></div></div>
          @if (menu()) {
            <div class="mt-10 flex items-center gap-3 overflow-hidden">
              <button (click)="category.set('All')" [class]="category() === 'All' ? 'rounded-full bg-ink px-5 py-3 text-sm font-bold text-white shadow-sm transition hover:bg-ink' : 'rounded-full bg-white px-5 py-3 text-sm font-bold text-muted shadow-sm transition hover:bg-ink hover:text-white'">All dishes</button>
              @for (item of categories(); track item) {
                <button (click)="category.set(item)" [class]="category() === item ? 'rounded-full bg-ink px-5 py-3 text-sm font-bold text-white shadow-sm transition hover:bg-ink' : 'rounded-full bg-white px-5 py-3 text-sm font-bold text-muted shadow-sm transition hover:bg-ink hover:text-white'">{{ item }}</button>
              }
            </div>
            <div class="mt-8 grid grid-cols-3 gap-6">@for (product of filteredProducts(); track product.id) {<cc-product-card [product]="product" (add)="cart.add(product)"></cc-product-card>} @empty {<div class="col-span-3 rounded-2xl bg-white p-16 text-center text-muted">No dishes match your search.</div>}</div>
          } @else {
            <div class="mt-12 rounded-2xl border border-orange-100 bg-orange-50 p-10"><p class="text-lg font-extrabold text-ink">No menu published for this date</p><p class="mt-2 text-sm leading-6 text-muted">{{ error() }}</p></div>
          }
        </section>
        @if (menu()) { <div><div class="mb-4 rounded-2xl border border-slate-200 bg-white p-5 shadow-card"><p class="text-sm font-extrabold text-ink">One pre-order per day</p><p class="mt-1 text-xs leading-5 text-muted">You can only order once per day.</p></div>@if (checkoutError()) { <div class="mb-4 rounded-2xl border border-red-100 bg-red-50 p-5 text-sm font-semibold leading-6 text-red-700">{{ checkoutError() }}</div> }<cc-cart-panel (checkout)="placeOrder()"></cc-cart-panel></div> }
      </main>
      }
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
  readonly checkoutError = signal('');
  readonly confirmation = signal<PlaceOrderResponse | null>(null);
  readonly role = signal<'Student' | 'Publisher'>('Student');
  readonly ordersVisible = signal(false);
  readonly categories = computed(() => [...new Set(this.products().map(product => product.category))]);
  readonly filteredProducts = computed(() => this.products().filter(product => (this.category() === 'All' || product.category === this.category()) && product.name.toLowerCase().includes(this.search().toLowerCase())));

  constructor() {
    this.loadDailyMenu();
  }

  private loadDailyMenu(): void {
    this.menusApi.getByDate(this.menuDate()).pipe(
      catchError(() => {
        this.products.set([]);
        this.menu.set(null);
        this.error.set('The canteen has not published a menu for this date yet. Please check again later.');
        return of(null);
      })
    ).subscribe(menu => {
      this.menu.set(menu);
      if (menu) {
        this.loadProductsForMenu(menu);
      }
    });
  }

  private loadProductsForMenu(menu: DailyMenu): void {
    const availableIds = new Set(menu.entries.map(entry => entry.menuItemId));
    this.productsApi.getProducts().pipe(
      catchError(() => {
        this.error.set('The menu is available, but its dishes could not be loaded.');
        return of({ items: [] });
      })
    ).subscribe(response => {
      this.error.set('');
      this.products.set(response.items.filter(product => availableIds.has(product.id)));
    });
  }

  placeOrder(): void {
    if (!this.cart.items().length) return;
    this.checkoutError.set('');
    const pickupStart = '12:00:00';
    this.ordersApi.placeOrder({ studentId: '11111111-1111-1111-1111-111111111111', menuDate: this.menuDate(), pickupStart, lines: this.cart.items().map(item => ({ menuItemId: item.product.id, quantity: item.quantity })) })
      .subscribe({
        next: order => { this.confirmation.set(order); this.cart.clear(); },
        error: (error: HttpErrorResponse) => {
          const code = error.error?.code;
          this.checkoutError.set(code === 'Order.OrdersClosed'
            ? 'Ordering for today closed at 10:00 AM. Please come back tomorrow!'
            : code === 'Order.AlreadyExists'
              ? 'You can only order once per day!'
              : 'This order could not be placed. Please check availability and try again.');
        }
      });
  }

  reset(): void { this.confirmation.set(null); this.error.set(''); }
  showOrders(): void { this.ordersVisible.set(true); }
}
