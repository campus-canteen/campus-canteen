import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { CanteenClockStore } from '../../core/state/canteen-clock.store';
import { OrdersApiService } from '../../core/api/orders-api.service';
import { problemMessage } from '../../core/api/api-error';
import { formatMenuDate, isClosed } from '../../core/time/canteen-time';
import { StudentOrder } from '../../core/models/api.models';
import { ButtonComponent } from '../../shared/ui/button.component';
import { TableComponent, TableFrameComponent } from '../../shared/ui/table.component';

/**
 * The student's orders, newest first (UC-08), with Change order (UC-20, R20) and Cancel order (UC-05, R2) while an order
 * can still be changed or cancelled. A table at every width (D51, UI4): day, pickup window, dishes, status and the
 * actions, scrolling sideways on a phone with the day in view.
 */
@Component({
  selector: 'cc-my-orders-page',
  imports: [RouterLink, ButtonComponent, TableFrameComponent, TableComponent],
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
      @if (orders().length) {
        <cc-table-frame class="mt-8" label="My orders">
          <table ccTable [stickyFirst]="true" data-orders>
            <thead>
              <tr>
                <th scope="col">Day</th>
                <th scope="col">Pickup</th>
                <th scope="col">Dishes</th>
                <th scope="col">Status</th>
                <th scope="col"><span class="sr-only">Actions</span></th>
              </tr>
            </thead>
            <tbody>
              @for (order of orders(); track order.id) {
                <tr [attr.data-order-date]="order.menuDate">
                  <td class="min-w-[8.5rem]">
                    <a [routerLink]="['/orders', order.id]" class="font-display text-base font-bold text-fg">{{ dateLabel(order.menuDate) }}</a>
                    <span class="block text-fg-muted">Order <span class="font-display font-semibold">#{{ order.id.slice(-6).toUpperCase() }}</span></span>
                  </td>
                  <td class="whitespace-nowrap font-display"><span class="text-base font-bold">{{ order.pickupStart.slice(0, 5) }}</span>&ngsp;<span class="text-fg-muted">to {{ order.pickupEnd.slice(0, 5) }}</span></td>
                  <td class="min-w-[10rem]">
                    <ul class="space-y-0.5">
                      @for (line of order.lines; track line.menuItemId) { <li><span class="font-display font-semibold">{{ line.quantity }}</span> × {{ line.name || 'Menu item' }}</li> }
                    </ul>
                  </td>
                  <td class="whitespace-nowrap"><span class="rounded px-2 py-0.5 font-semibold" [class]="statusClass(order.status)">{{ statusText(order.status) }}</span></td>
                  <td class="w-px">
                    @if (canCancel(order)) {
                      <div class="flex flex-nowrap justify-end gap-2">
                        <a ccButton variant="secondary" routerLink="/" [queryParams]="{ day: order.menuDate, change: order.id }" class="whitespace-nowrap no-underline">Change order</a>
                        <button (click)="cancel(order)" [disabled]="cancelling() === order.id" ccButton variant="danger" class="whitespace-nowrap">{{ cancelling() === order.id ? 'Cancelling…' : 'Cancel order' }}</button>
                      </div>
                    }
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </cc-table-frame>
      } @else if (!loading() && !error()) {
        <div class="mt-8 rounded border border-dashed border-rim-strong p-16 text-center">
          <p class="font-display text-xl font-bold text-fg">You have no orders yet.</p>
          <p class="mt-1 text-sm text-fg-muted">Pick a dish and a pickup window on the menu; your order shows up here.</p>
        </div>
      }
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
    return status === 'Placed' ? 'bg-sunken text-fg' : status === 'PickedUp' ? 'bg-ok-soft text-ok'
      : status === 'NoShow' ? 'bg-danger-soft text-danger' : 'bg-sunken text-fg-muted';
  }
}
