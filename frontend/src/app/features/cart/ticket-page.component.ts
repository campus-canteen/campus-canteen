import { Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { catchError, map, of, switchMap } from 'rxjs';
import { CartStore } from '../../core/state/cart.store';
import { CanteenClockStore } from '../../core/state/canteen-clock.store';
import { DailyMenusApiService } from '../../core/api/daily-menus-api.service';
import { problemMessage } from '../../core/api/api-error';
import { DailyMenu, IsoDate } from '../../core/models/api.models';
import { formatMenuDate, isClosed, orderDeadline } from '../../core/time/canteen-time';
import { ButtonComponent } from '../../shared/ui/button.component';
import { CartPanelComponent } from './cart-panel.component';

/**
 * The ticket as a page (`/ticket`, the bottom bar's Ticket and the menu's ticket bar on a phone or tablet): the cart from
 * `CartStore`, the cutoff with its countdown, the cart day's pickup windows with the API's live numbers, and placing the
 * order. Below 1024 px the chosen window, the total and Place pre-order are pinned in a bar above the bottom bar (the
 * panel's `pinned`), so the primary action stays in thumb reach below a long list of windows. On a desktop the same
 * ticket is also the menu's side panel. While the cart changes a placed order (R20), the same ticket saves the change.
 */
@Component({
  selector: 'cc-ticket-page',
  imports: [RouterLink, ButtonComponent, CartPanelComponent],
  template: `
    <main class="mx-auto max-w-xl px-4 pb-28 pt-6 md:px-8 md:pt-10 lg:pb-10">
      <h1 class="font-display text-4xl font-bold text-fg md:text-5xl">Your ticket</h1>
      @if (cart.items().length === 0 && !cart.changing()) {
        <div class="mt-6 rounded-lg border border-dashed border-rim-strong bg-surface p-6">
          <p class="font-display text-xl font-bold text-fg">Your ticket is empty</p>
          <p class="mt-1 text-sm text-fg-muted">Add a dish from the menu to start it.</p>
          <a ccButton variant="secondary" routerLink="/" class="mt-5 no-underline">Go to the menu</a>
        </div>
      } @else if (loading()) {
        <div class="mt-6 rounded border border-rim bg-surface p-10 text-center text-sm text-fg-muted" role="status">Loading the pickup windows…</div>
      } @else if (menu(); as dayMenu) {
        @if (error()) { <div class="mt-6 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold leading-6 text-danger" role="alert">{{ error() }}</div> }
        <cc-cart-panel class="mt-6" [titled]="false" [pinned]="true" [slots]="dayMenu.slots" [dateLabel]="label()" [deadline]="deadline()" [closed]="closed()" [placing]="placing()" (checkout)="placeOrder()" />
        <a ccButton variant="quiet" [routerLink]="['/']" [queryParams]="{ day: dayMenu.date }" class="mt-4 w-full no-underline">Add more from the menu</a>
      } @else {
        <div class="mt-6 rounded-lg border border-rim bg-surface p-6">
          <p class="font-display text-xl font-bold text-fg">The menu for this ticket did not load</p>
          <p class="mt-1 text-sm leading-6 text-fg-muted">{{ error() || 'The menu for ' + label() + ' is no longer published.' }}</p>
          <a ccButton variant="secondary" routerLink="/" class="mt-5 no-underline">Go to the menu</a>
        </div>
      }
    </main>
  `
})
export class TicketPageComponent {
  private readonly menusApi = inject(DailyMenusApiService);
  private readonly router = inject(Router);
  private readonly clock = inject(CanteenClockStore);
  readonly cart = inject(CartStore);
  readonly menu = signal<DailyMenu | null>(null);
  readonly loading = signal(true);
  readonly placing = signal(false);
  readonly error = signal('');

  readonly label = computed(() => {
    const date = this.cart.date();
    return date === this.clock.day()?.today ? `Today, ${formatMenuDate(date)}` : date ? formatMenuDate(date) : '';
  });
  readonly closed = computed(() => {
    const day = this.clock.day();
    return !!day && isClosed(this.cart.date(), day);
  });
  readonly deadline = computed(() => {
    const day = this.clock.day();
    return day ? orderDeadline(this.cart.date(), day, this.clock.countdown()) : '';
  });

  constructor() {
    if (this.cart.items().length || this.cart.changing()) this.load(this.cart.date());
  }

  /** Places the order, or saves the change to the order being changed; either way the order's page shows the result. */
  placeOrder(): void {
    if (!this.menu() || !this.cart.pickupStart()) return;
    this.error.set('');
    this.placing.set(true);
    this.cart.checkout().subscribe({
      next: ({ orderId, changed }) => {
        this.placing.set(false);
        void (changed ? this.router.navigate(['/orders', orderId], { queryParams: { changed: 1 } }) : this.router.navigate(['/orders', orderId]));
      },
      error: (error: unknown) => {
        this.placing.set(false);
        this.error.set(problemMessage(error, 'This order could not be saved. Please check availability and try again.'));
        this.load(this.cart.date());
      }
    });
  }

  /** The clock, then the cart day's menu (its windows' places change as others order). */
  private load(date: IsoDate): void {
    this.clock.load().pipe(
      switchMap(() => this.menusApi.getRange(date, date)),
      map(menus => menus.items.find(menu => menu.date === date) ?? null),
      catchError((error: unknown) => {
        this.error.set(problemMessage(error, 'The pickup windows could not be loaded. Please try again.'));
        return of(null);
      })
    ).subscribe(menu => {
      this.menu.set(menu);
      this.loading.set(false);
      if (menu) this.cart.keepPickupIn(menu.slots);
    });
  }
}
