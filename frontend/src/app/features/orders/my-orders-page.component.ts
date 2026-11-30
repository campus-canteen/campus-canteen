import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { CanteenClockStore } from '../../core/state/canteen-clock.store';
import { OrdersApiService } from '../../core/api/orders-api.service';
import { problemMessage } from '../../core/api/api-error';
import { formatMenuDate, isClosed } from '../../core/time/canteen-time';
import { StudentOrder } from '../../core/models/api.models';
import { ButtonComponent } from '../../shared/ui/button.component';

/**
 * The student's orders, newest first (UC-08), with Change order (UC-20, R20) and Cancel order (UC-05, R2) while an order
 * can still be changed or cancelled.
 */
@Component({
  selector: 'cc-my-orders-page',
  imports: [RouterLink, ButtonComponent],
  template: `
    <main class="mx-auto max-w-[1100px] px-4 py-6 md:px-8 md:py-10 xl:px-12">
      <div class="flex flex-wrap items-end justify-between gap-4 md:gap-8">
        <div>
          <h1 class="font-display text-4xl font-bold text-fg md:text-5xl">My orders</h1>
          <p class="mt-3 text-base text-fg-muted">Newest first. @if (day(); as canteen) {An order can be changed or cancelled until {{ canteen.cutoff }} on its menu day.}</p>
        </div>
        <a ccButton variant="secondary" routerLink="/" class="no-underline">Back to menu</a>
      </div>
      @if (message()) { <div class="mt-8 rounded border border-ok/40 bg-ok-soft p-4 text-sm font-semibold text-ok">{{ message() }}</div> }
      @if (error()) { <div class="mt-8 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ error() }}</div> }
      <div class="mt-8 space-y-4">
        @for (order of orders(); track order.id) {
          <article class="flex overflow-hidden rounded border border-rim bg-surface">
            <div class="flex w-24 shrink-0 sm:w-36 flex-col justify-center border-r border-dashed border-rim-strong bg-sunken px-3 py-4 text-fg sm:px-5">
              <p class="text-sm text-fg-muted">Pickup</p>
              <p class="font-display text-3xl font-bold leading-tight">{{ order.pickupStart.slice(0, 5) }}</p>
              <p class="text-sm text-fg-muted">until {{ order.pickupEnd.slice(0, 5) }}</p>
            </div>
            <div class="flex min-w-0 flex-1 flex-col gap-4 p-4 sm:flex-row sm:items-center sm:justify-between sm:gap-6 sm:p-5">
              <div class="min-w-0">
                <a [routerLink]="['/orders', order.id]" class="font-display text-xl font-bold text-fg">{{ dateLabel(order.menuDate) }}</a>
                <p class="mt-1 text-sm text-fg-muted">Order <span class="font-display font-bold">#{{ order.id.slice(-6).toUpperCase() }}</span></p>
                <ul class="mt-3 flex flex-wrap gap-2">
                  @for (line of order.lines; track line.menuItemId) { <li class="rounded border border-rim bg-canvas px-3 py-1 text-sm text-fg">{{ line.quantity }} × {{ line.name || 'Menu item' }}</li> }
                </ul>
              </div>
              <div class="flex shrink-0 flex-wrap items-center gap-3">
                <span class="rounded border px-2 py-0.5 text-sm font-semibold" [class]="statusClass(order.status)">{{ statusText(order.status) }}</span>
                @if (canCancel(order)) {
                  <a ccButton variant="secondary" routerLink="/" [queryParams]="{ day: order.menuDate, change: order.id }" class="whitespace-nowrap no-underline">Change order</a>
                  <button (click)="cancel(order)" [disabled]="cancelling() === order.id" ccButton variant="danger" class="whitespace-nowrap">{{ cancelling() === order.id ? 'Cancelling…' : 'Cancel order' }}</button>
                }
              </div>
            </div>
          </article>
        } @empty {
          @if (!loading() && !error()) {
            <div class="rounded border border-dashed border-rim-strong p-16 text-center">
              <p class="font-display text-xl font-bold text-fg">You have no orders yet.</p>
              <p class="mt-1 text-sm text-fg-muted">Pick a dish and a pickup window on the menu; your order shows up here.</p>
            </div>
          }
        }
      </div>
    </main>
  `
})
export class MyOrdersPageComponent {
  private readonly clock = inject(CanteenClockStore);
  private readonly ordersApi = inject(OrdersApiService);
  readonly orders = signal<StudentOrder[]>([]);
  readonly loading = signal(false);
  readonly cancelling = signal('');
  readonly message = signal('');
  readonly error = signal('');
  readonly day = this.clock.day;

  constructor() { this.loadOrders(); }

  /** Loads the canteen's day and the orders; a reload after a cancel keeps the cancel's message on screen. */
  loadOrders(clearMessages = true): void {
    this.loading.set(true);
    if (clearMessages) this.error.set('');
    forkJoin({ settings: this.clock.load(), orders: this.ordersApi.getMyOrders() }).subscribe({
      next: ({ orders }) => { this.orders.set(orders.items); this.loading.set(false); },
      error: (error: unknown) => { this.error.set(problemMessage(error, 'Orders could not be loaded. Please try again.')); this.loading.set(false); }
    });
  }

  /** A hint only (R2, R20): the API refuses a late cancel or change with Order.CancelWindowClosed or Order.OrdersClosed. */
  canCancel(order: StudentOrder): boolean {
    const day = this.day();
    return order.status === 'Placed' && !!day && !isClosed(order.menuDate, day);
  }

  cancel(order: StudentOrder): void {
    this.cancelling.set(order.id);
    this.message.set('');
    this.error.set('');
    this.ordersApi.cancelOrder(order.id).subscribe({
      next: () => { this.cancelling.set(''); this.message.set(`Order #${order.id.slice(-6).toUpperCase()} cancelled. Its portions went back to the menu.`); this.loadOrders(false); },
      error: (error: unknown) => { this.cancelling.set(''); this.error.set(problemMessage(error, 'The order could not be cancelled.')); this.loadOrders(false); }
    });
  }

  dateLabel(date: string): string {
    return formatMenuDate(date);
  }

  statusText(status: string): string {
    return status === 'PickedUp' ? 'Picked up' : status === 'NoShow' ? 'No-show' : status;
  }

  statusClass(status: string): string {
    return status === 'Placed' ? 'border-rim bg-sunken text-fg' : status === 'PickedUp' ? 'border-ok/40 bg-ok-soft text-ok'
      : status === 'NoShow' ? 'border-danger/40 bg-danger-soft text-danger' : 'border-rim bg-canvas text-fg-muted';
  }
}
