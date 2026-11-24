import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { StudentOrder } from '../../core/models/api.models';
import { CanteenApiService } from '../../core/api/canteen-api.service';
import { OrdersApiService } from '../../core/api/orders-api.service';
import { problemMessage } from '../../core/api/api-error';
import { CanteenDay, canteenDay, formatMenuDate } from '../../core/time/canteen-time';
import { IconComponent } from '../../shared/icon.component';
import { ButtonComponent } from '../../shared/ui/button.component';

/**
 * One of the student's orders at `/orders/:id`, shown as the ticket's tear-off stub with the pickup time large (README
 * §8.5): where placing an order lands, and a URL that still works after a reload. The API has no route for one order,
 * so the page finds it among the student's orders (newest first, so a new order is on the first page).
 */
@Component({
  selector: 'cc-order-page',
  imports: [RouterLink, IconComponent, ButtonComponent],
  template: `
    <main class="grid place-items-center px-4 py-10 md:min-h-[calc(100vh-4rem)] md:px-12 md:py-16">
      @if (order(); as placed) {
        <section class="w-full max-w-[520px] rounded-lg border border-rim bg-surface p-6 text-fg shadow-lift md:p-10">
          <div class="flex items-center gap-4">
            @if (placed.status === 'Placed') {
              <span class="grid h-12 w-12 shrink-0 place-items-center rounded bg-ok-soft text-ok"><cc-icon name="check" class="h-6 w-6" /></span>
            }
            <div>
              <h1 class="font-display text-3xl font-bold leading-tight">{{ placed.status === 'Placed' ? 'Lunch is on its way.' : 'Order ' + number() }}</h1>
              <p class="text-sm text-fg-muted">
                @if (placed.status === 'Placed') { Order <span class="font-display font-bold text-fg">{{ number() }}</span> is with the kitchen. }
                @else { {{ statusText(placed.status) }} }
              </p>
            </div>
          </div>
          <div class="perforation -mx-6 mb-6 mt-7 md:-mx-10" aria-hidden="true"></div>
          <p class="text-sm font-semibold">Pick it up {{ day() }}</p>
          <p class="mt-1 font-display text-6xl font-bold leading-none md:text-7xl">{{ placed.pickupStart.slice(0, 5) }}</p>
          @if (placed.status === 'Placed') {
            <p class="mt-6 max-w-sm text-sm leading-6 text-fg-muted">Changed your mind? Cancel it in My orders{{ canteen() ? ' until ' + canteen()!.cutoff : '' }} on {{ day() }}.</p>
          }
          <div class="mt-8 grid grid-cols-1 gap-3 sm:grid-cols-2">
            <a ccButton variant="secondary" routerLink="/orders" class="no-underline">My orders</a>
            <a ccButton routerLink="/" class="no-underline">Back to menu</a>
          </div>
        </section>
      } @else if (!loading()) {
        <section class="w-full max-w-[520px] rounded-lg border border-rim bg-surface p-6 md:p-10">
          <h1 class="font-display text-3xl font-bold text-fg">Order not found</h1>
          <p class="mt-2 text-sm leading-6 text-fg-muted">{{ error() || 'This order is not among your orders.' }}</p>
          <a ccButton variant="secondary" routerLink="/orders" class="mt-6 no-underline">My orders</a>
        </section>
      }
    </main>
  `
})
export class OrderPageComponent {
  private readonly canteenApi = inject(CanteenApiService);
  private readonly ordersApi = inject(OrdersApiService);
  /** From the URL (`withComponentInputBinding`). */
  readonly id = input('');
  readonly order = signal<StudentOrder | null>(null);
  readonly canteen = signal<CanteenDay | null>(null);
  readonly loading = signal(true);
  readonly error = signal('');
  readonly day = computed(() => {
    const order = this.order();
    if (!order) return '';
    return order.menuDate === this.canteen()?.today ? 'today' : formatMenuDate(order.menuDate);
  });
  readonly number = computed(() => `#${(this.order()?.id ?? '').slice(-6).toUpperCase()}`);

  constructor() {
    // Loads again when the id changes while the page stays (one order's page to another's).
    effect(() => this.load(this.id()));
  }

  statusText(status: string): string {
    return status === 'PickedUp' ? 'Picked up.' : status === 'NoShow' ? 'Not collected.' : `${status}.`;
  }

  private load(id: string): void {
    this.loading.set(true);
    this.error.set('');
    forkJoin({ settings: this.canteenApi.getSettings(), orders: this.ordersApi.getMyOrders() }).subscribe({
      next: ({ settings, orders }) => {
        this.canteen.set(canteenDay(settings));
        this.order.set(orders.items.find(order => order.id === id) ?? null);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.order.set(null);
        this.error.set(problemMessage(error, 'Your orders could not be loaded. Please try again.'));
        this.loading.set(false);
      }
    });
  }
}
