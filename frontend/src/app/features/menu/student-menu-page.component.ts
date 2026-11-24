import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { catchError, forkJoin, of, switchMap } from 'rxjs';
import { ProductCardComponent } from './product-card.component';
import { CartPanelComponent } from '../cart/cart-panel.component';
import { ChipComponent } from '../../shared/ui/chip.component';
import { IconComponent } from '../../shared/icon.component';
import { foodTone } from '../../shared/ui/food';
import { CanteenApiService } from '../../core/api/canteen-api.service';
import { MenuItemsApiService } from '../../core/api/menu-items-api.service';
import { DailyMenusApiService } from '../../core/api/daily-menus-api.service';
import { OrdersApiService } from '../../core/api/orders-api.service';
import { problemMessage } from '../../core/api/api-error';
import { CartStore } from '../../core/state/cart.store';
import { addDays, CanteenDay, canteenDay, formatMenuDate, isClosed } from '../../core/time/canteen-time';
import { DailyMenu, IsoDate, MenuDish, Product } from '../../core/models/api.models';

/** How far ahead a student can see published menus (D11: any published menu, until its own cutoff). */
export const DAYS_AHEAD = 14;

/**
 * The student's ordering page: the published menus from the canteen's today on, the chosen day's dishes with the
 * portions left, and the cart with the pickup window. It loads everything each time it is shown, so a menu published in
 * the manager's area, or an order just placed, is always visible. Today and the cutoff come from the API (D31). The cart
 * is the root `CartStore`, so coming back to the menu shows the day the cart is for, with its dishes.
 */
@Component({
  selector: 'cc-student-menu-page',
  imports: [FormsModule, ProductCardComponent, CartPanelComponent, ChipComponent, IconComponent],
  template: `
    <main class="mx-auto grid max-w-[1560px] grid-cols-1 gap-8 px-4 py-6 md:px-8 md:py-10 lg:grid-cols-[minmax(0,1fr)_360px] xl:grid-cols-[minmax(0,1fr)_400px] xl:gap-12 xl:px-12">
      <section>
        <div class="flex items-center justify-between gap-8">
          <div>
            <h1 class="font-display text-3xl font-bold leading-[1.05] text-fg md:text-5xl">{{ menuDate() ? 'Menu for ' + label(menuDate()) : 'Lunch menus' }}</h1>
            @if (day(); as canteen) {
              <p class="mt-4 flex flex-wrap items-center gap-3 text-base text-fg-muted">
                @if (menuDate()) {
                  <span [class]="closed(menuDate()) ? closedPill : openPill">{{ closed(menuDate()) ? 'Closed at ' + canteen.cutoff : 'Open until ' + canteen.cutoff }}</span>
                }
                One order per day; you can cancel it in My orders until {{ canteen.cutoff }} that day.
              </p>
            }
          </div>
        </div>

        @if (loading()) {
          <div class="mt-10 rounded border border-rim bg-surface p-10 text-center text-sm text-fg-muted">Loading the menus…</div>
        } @else if (menus().length === 0) {
          <div class="mt-10 rounded-lg border border-rim bg-surface p-10">
            <p class="font-display text-2xl font-bold text-fg">No menu published yet</p>
            <p class="mt-2 max-w-prose text-sm leading-6 text-fg-muted">{{ error() || 'The canteen has not published a menu for today or the next two weeks. Check again later in the day.' }}</p>
          </div>
        } @else {
          <div class="mt-8 flex flex-wrap items-center gap-3">
            @for (menu of menus(); track menu.id) {
              <button ccChip (click)="selectDate(menu.date)" [pressed]="menu.date === menuDate()">
                {{ label(menu.date) }}@if (closed(menu.date)) {<span class="font-normal">closed</span>}
              </button>
            }
          </div>
          @if (closed(menuDate())) {
            <div class="mt-6 rounded border border-closed/40 bg-closed-soft p-4 text-sm font-semibold text-closed">Ordering for {{ label(menuDate()) }} closed at {{ day()?.cutoff }}. You can still look at the menu, or pick a later day.</div>
          }
          <div class="mt-6 flex flex-wrap items-center gap-2">
            <button ccChip (click)="category.set('All')" [pressed]="category() === 'All'">All dishes</button>
            @for (item of categories(); track item) {
              <button ccChip (click)="category.set(item)" [pressed]="category() === item" [tone]="tone(item)">{{ item }}</button>
            }
            <label class="relative w-full sm:ml-auto sm:w-64">
              <span class="sr-only">Search the menu</span>
              <cc-icon name="search" class="absolute left-3 top-1/2 -translate-y-1/2 text-fg-muted" />
              <input type="search" [(ngModel)]="search" placeholder="Search the menu"
                class="h-tap w-full rounded border border-rim-strong bg-surface pl-10 pr-3 text-base text-fg transition-colors duration-quick ease-out placeholder:text-fg-muted hover:border-fg">
            </label>
          </div>
          @if (error()) { <div class="mt-6 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ error() }}</div> }
          <div class="mt-6 grid grid-cols-1 items-stretch gap-4 sm:grid-cols-2 xl:grid-cols-3 xl:gap-6">
            @for (dish of filteredDishes(); track dish.id) {
              <cc-product-card [product]="dish" [portionsLeft]="dish.portionsLeft" [portionsTotal]="dish.portionsTotal" [inCart]="cart.quantityOf(dish.id)" [closed]="closed(menuDate())" (add)="cart.add(dish)"></cc-product-card>
            } @empty {
              <div class="col-span-full rounded border border-dashed border-rim-strong p-16 text-center text-fg-muted">No dish on this menu matches your search.</div>
            }
          </div>
        }
      </section>

      @if (selectedMenu(); as menu) {
        <div>
          @if (checkoutError()) { <div class="mb-4 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold leading-6 text-danger">{{ checkoutError() }}</div> }
          <cc-cart-panel [slots]="menu.slots" [selectedSlot]="pickupStart()" [dateLabel]="label(menu.date)" [disabled]="closed(menu.date) || placing()"
            (slotChange)="pickupStart.set($event)" (checkout)="placeOrder()"></cc-cart-panel>
        </div>
      }
    </main>
  `
})
export class StudentMenuPageComponent {
  private readonly canteen = inject(CanteenApiService);
  private readonly productsApi = inject(MenuItemsApiService);
  private readonly menusApi = inject(DailyMenusApiService);
  private readonly ordersApi = inject(OrdersApiService);
  private readonly router = inject(Router);
  readonly cart = inject(CartStore);
  /** The search box, bound with [(ngModel)]. */
  readonly search = signal('');

  readonly day = signal<CanteenDay | null>(null);
  readonly menus = signal<DailyMenu[]>([]);
  readonly products = signal<Product[]>([]);
  readonly menuDate = signal<IsoDate>('');
  readonly pickupStart = signal('');
  readonly category = signal('All');
  readonly loading = signal(true);
  readonly placing = signal(false);
  readonly error = signal('');
  readonly checkoutError = signal('');

  readonly selectedMenu = computed(() => this.menus().find(menu => menu.date === this.menuDate()) ?? null);
  readonly dishes = computed<MenuDish[]>(() => {
    const menu = this.selectedMenu();
    if (!menu) return [];
    const byId = new Map(this.products().map(product => [product.id, product]));
    return menu.entries.flatMap(entry => {
      const product = byId.get(entry.menuItemId);
      return product ? [{ ...product, portionsLeft: entry.portionsLeft, portionsTotal: entry.portionsTotal }] : [];
    });
  });
  readonly categories = computed(() => [...new Set(this.dishes().map(dish => dish.category))]);
  readonly filteredDishes = computed(() => {
    const query = this.search().trim().toLowerCase();
    return this.dishes().filter(dish => (this.category() === 'All' || dish.category === this.category()) && dish.name.toLowerCase().includes(query));
  });

  constructor() {
    this.load();
  }

  label(date: IsoDate): string {
    return date === this.day()?.today ? `Today, ${formatMenuDate(date)}` : formatMenuDate(date);
  }

  closed(date: IsoDate): boolean {
    const day = this.day();
    return !!date && !!day && isClosed(date, day);
  }

  selectDate(date: IsoDate): void {
    if (date === this.menuDate()) return;
    this.menuDate.set(date);
    this.category.set('All');
    this.checkoutError.set('');
    this.cart.forDate(date);
    this.pickupStart.set(this.firstFreeSlot());
  }

  readonly openPill = 'rounded border border-ok/40 bg-ok-soft px-3 py-0.5 text-sm font-semibold text-ok';
  readonly closedPill = 'rounded border border-closed/40 bg-closed-soft px-3 py-0.5 text-sm font-semibold text-closed';
  readonly tone = foodTone;

  placeOrder(): void {
    const menu = this.selectedMenu();
    if (!menu || !this.cart.items().length || !this.pickupStart()) return;
    this.checkoutError.set('');
    this.placing.set(true);
    this.ordersApi.placeOrder({
      menuDate: menu.date,
      pickupStart: this.pickupStart(),
      lines: this.cart.items().map(item => ({ menuItemId: item.product.id, quantity: item.quantity }))
    }).subscribe({
      next: order => { this.placing.set(false); this.cart.clear(); void this.router.navigate(['/orders', order.id]); },
      error: (error: unknown) => {
        this.placing.set(false);
        this.checkoutError.set(problemMessage(error, 'This order could not be placed. Please check availability and try again.'));
        this.load(menu.date);
      }
    });
  }

  /**
   * Loads the canteen's day, then the menus from its today on and the active dishes. It keeps the chosen day, or else the
   * cart's day, when that is still published; otherwise it chooses the first open day.
   */
  private load(keepDate: IsoDate | undefined = this.cart.items().length ? this.cart.date() : undefined): void {
    this.canteen.getSettings().pipe(
      switchMap(settings => {
        const day = canteenDay(settings);
        return forkJoin({
          day: of(day),
          menus: this.menusApi.getRange(day.today, addDays(day.today, DAYS_AHEAD)),
          products: this.productsApi.getProducts()
        });
      }),
      catchError((error: unknown) => {
        this.error.set(problemMessage(error, 'The menus could not be loaded. Please try again.'));
        return of({ day: null, menus: { items: [] as DailyMenu[] }, products: { items: [] as Product[] } });
      })
    ).subscribe(({ day, menus, products }) => {
      this.loading.set(false);
      this.day.set(day);
      this.menus.set(menus.items);
      this.products.set(products.items);
      const dates = menus.items.map(menu => menu.date);
      const date = keepDate && dates.includes(keepDate) ? keepDate : dates.find(d => !this.closed(d)) ?? dates[0] ?? '';
      this.cart.forDate(date);
      this.menuDate.set(date);
      if (!this.selectedMenu()?.slots.some(slot => slot.start === this.pickupStart() && slot.booked < slot.capacity)) {
        this.pickupStart.set(this.firstFreeSlot());
      }
    });
  }

  private firstFreeSlot(): string {
    return this.selectedMenu()?.slots.find(slot => slot.booked < slot.capacity)?.start ?? '';
  }
}
