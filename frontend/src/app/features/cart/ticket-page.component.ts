import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { catchError, forkJoin, map, of, switchMap } from 'rxjs';
import { CartStore } from '../../core/state/cart.store';
import { WalletStore } from '../../core/state/wallet.store';
import { CanteenClockStore } from '../../core/state/canteen-clock.store';
import { DailyMenusApiService } from '../../core/api/daily-menus-api.service';
import { MenuItemsApiService } from '../../core/api/menu-items-api.service';
import { problemMessage } from '../../core/api/api-error';
import { DailyMenu, IsoDate } from '../../core/models/api.models';
import { formatMenuDate, isClosed, orderDeadline } from '../../core/time/canteen-time';
import { ButtonComponent } from '../../shared/ui/button.component';
import { CartPanelComponent } from './cart-panel.component';
import { dishesOf } from '../menu/serving-line';

/**
 * The ticket as a page (`/ticket`, the bottom bar's Ticket and the menu's ticket bar on a phone or tablet): the cart from
 * `CartStore`, the cutoff with its countdown, the cart day's pickup windows with the API's live numbers, and placing the
 * order. Below 1024 px the chosen window, the total and Place pre-order are pinned in a bar above the bottom bar (the
 * panel's `pinned`), so the primary action stays in thumb reach below a long list of windows. On a desktop the same
 * ticket is also the menu's side panel. While the cart changes a placed order (R20), the same ticket saves the change.
 * Opened with the cart's day known but its saved cart not yet read (after a reload), it loads that cart too (D60).
 */
@Component({
  selector: 'cc-ticket-page',
  imports: [RouterLink, ButtonComponent, CartPanelComponent],
  template: `
    <main class="mx-auto max-w-xl px-4 pb-28 pt-6 md:px-8 md:pt-10 lg:pb-10">
      <h1 class="font-display text-4xl font-bold text-fg md:text-5xl" i18n="@@ticket.title">Your ticket</h1>
      @if (loading() && cart.date()) {
        <div class="mt-6 rounded border border-rim bg-surface p-10 text-center text-sm text-fg-muted" role="status" i18n="@@ticket.loading">Loading the pickup windows…</div>
      } @else if (cart.items().length === 0 && !cart.changing()) {
        <div class="mt-6 rounded-lg border border-dashed border-rim-strong bg-surface p-6">
          <p class="font-display text-xl font-bold text-fg" i18n="@@ticket.empty">Your ticket is empty</p>
          <p class="mt-1 text-sm text-fg-muted" i18n="@@ticket.emptyHint">Add a dish from the menu to start it.</p>
          <a ccButton variant="secondary" routerLink="/" class="mt-5 no-underline" i18n="@@ticket.goToMenu">Go to the menu</a>
        </div>
      } @else if (menu(); as dayMenu) {
        @if (error()) { <div class="mt-6 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold leading-6 text-danger" role="alert">{{ error() }}</div> }
        <cc-cart-panel class="mt-6" [titled]="false" [pinned]="true" [slots]="dayMenu.slots" [date]="dayMenu.date" [deadline]="deadline()" [closed]="closed()" [placing]="placing()" (checkout)="placeOrder()" />
        <a ccButton variant="quiet" [routerLink]="['/']" [queryParams]="{ day: dayMenu.date }" class="mt-4 w-full no-underline" i18n="@@ticket.addMore">Add more from the menu</a>
      } @else {
        <div class="mt-6 rounded-lg border border-rim bg-surface p-6">
          <p class="font-display text-xl font-bold text-fg" i18n="@@ticket.menuMissing">The menu for this ticket did not load</p>
          <p class="mt-1 text-sm leading-6 text-fg-muted">
            @if (error()) { {{ error() }} } @else { <ng-container i18n="@@ticket.menuGone">The menu for {{ menuDay() }} is no longer published.</ng-container> }
          </p>
          <a ccButton variant="secondary" routerLink="/" class="mt-5 no-underline" i18n="@@ticket.goToMenu">Go to the menu</a>
        </div>
      }
    </main>
  `
})
export class TicketPageComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly menusApi = inject(DailyMenusApiService);
  private readonly productsApi = inject(MenuItemsApiService);
  private readonly router = inject(Router);
  private readonly clock = inject(CanteenClockStore);
  readonly cart = inject(CartStore);
  private readonly wallet = inject(WalletStore);
  readonly menu = signal<DailyMenu | null>(null);
  readonly loading = signal(true);
  readonly placing = signal(false);
  readonly error = signal('');

  /** The cart's day in a sentence ("Tue 24 Nov"); shown only while the cart has a day. */
  readonly menuDay = computed(() => formatMenuDate(this.cart.date()));
  readonly closed = computed(() => {
    const day = this.clock.day();
    return !!day && isClosed(this.cart.date(), day);
  });
  readonly deadline = computed(() => {
    const day = this.clock.day();
    return day ? orderDeadline(this.cart.date(), day, this.clock.countdown()) : '';
  });

  constructor() {
    // The ticket's *Pay with* hint (D66): the balance as it is now, after any order or top-up since.
    this.wallet.load();
    if (this.cart.date()) this.load(this.cart.date());
  }

  /** Places the order, or saves the change to the order being changed; either way the order's page shows the result. */
  placeOrder(): void {
    if (!this.menu() || !this.cart.pickupStart()) return;
    this.error.set('');
    this.placing.set(true);
    this.cart.checkout().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: ({ orderId, changed }) => {
        this.placing.set(false);
        void this.router.navigate(['/orders', orderId], { queryParams: changed ? { changed: 1 } : { placed: 1 } });
      },
      error: (error: unknown) => {
        this.placing.set(false);
        this.error.set(problemMessage(error, $localize`:@@order.saveFailed:This order could not be saved. Please check availability and try again.`));
        this.load(this.cart.date());
        this.wallet.load();
      }
    });
  }

  /**
   * The clock, then the cart day's menu (its windows' places change as others order) and the dishes, so the cart can
   * read the day's saved cart when it has not yet (`forDate` does nothing otherwise).
   */
  private load(date: IsoDate): void {
    this.clock.load().pipe(
      switchMap(() => forkJoin({ menus: this.menusApi.getRange(date, date), products: this.productsApi.getProducts() })),
      map(({ menus, products }) => {
        const menu = menus.items.find(candidate => candidate.date === date) ?? null;
        return { menu, dishes: menu ? dishesOf(menu, products.items) : [] };
      }),
      catchError((error: unknown) => {
        this.error.set(problemMessage(error, $localize`:@@ticket.loadFailed:The pickup windows could not be loaded. Please try again.`));
        return of({ menu: null, dishes: [] });
      }),
      takeUntilDestroyed(this.destroyRef)
    ).subscribe(({ menu, dishes }) => {
      this.menu.set(menu);
      this.loading.set(false);
      if (!menu) return;
      this.cart.forDate(date, dishes, menu.slots);
      this.cart.keepPickupIn(menu.slots);
    });
  }
}
