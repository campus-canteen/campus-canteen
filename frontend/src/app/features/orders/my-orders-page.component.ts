import { Component, inject, output, signal } from '@angular/core';
import { forkJoin } from 'rxjs';
import { CanteenApiService } from '../../core/api/canteen-api.service';
import { OrdersApiService } from '../../core/api/orders-api.service';
import { problemMessage } from '../../core/api/api-error';
import { StudentIdentity } from '../../core/state/student-identity';
import { CanteenDay, canteenDay, formatMenuDate, isClosed } from '../../core/time/canteen-time';
import { StudentOrder } from '../../core/models/api.models';

/** The student's orders, newest first (UC-08), with a cancel button while an order can still be cancelled (UC-05, R2). */
@Component({
  selector: 'cc-my-orders-page',
  template: `
    <main class="mx-auto max-w-[1100px] px-12 py-10">
      <div class="flex items-end justify-between gap-8">
        <div>
          <h1 class="font-display text-5xl font-extrabold tracking-tight text-ink">My orders</h1>
          <p class="mt-3 text-[15px] text-muted">Newest first. @if (day(); as canteen) {An order can be cancelled until {{ canteen.cutoff }} on its menu day.}</p>
        </div>
        <button (click)="back.emit()" class="rounded-full border-2 border-ink bg-white px-5 py-2.5 text-sm font-semibold text-ink transition hover:bg-mustard-soft">Back to menu</button>
      </div>
      @if (message()) { <div class="mt-8 rounded-2xl border-2 border-ink bg-mint-soft p-5 text-sm font-medium text-ink">{{ message() }}</div> }
      @if (error()) { <div class="mt-8 rounded-2xl border-2 border-ink bg-tomato-soft p-5 text-sm font-medium text-tomato-ink">{{ error() }}</div> }
      <div class="mt-8 space-y-4">
        @for (order of orders(); track order.id) {
          <article class="flex overflow-hidden rounded-2xl border-2 border-ink bg-white" [class.opacity-70]="order.status === 'Cancelled'">
            <div class="flex w-36 shrink-0 flex-col justify-center border-r-2 border-dashed border-ink/40 bg-tray px-5 py-4 text-white">
              <p class="text-xs text-white/80">Pickup</p>
              <p class="font-display text-3xl font-extrabold leading-tight">{{ order.pickupStart.slice(0, 5) }}</p>
              <p class="text-xs text-white/80">until {{ order.pickupEnd.slice(0, 5) }}</p>
            </div>
            <div class="flex flex-1 items-center justify-between gap-6 p-5">
              <div class="min-w-0">
                <p class="font-display text-xl font-bold text-ink">{{ dateLabel(order.menuDate) }}</p>
                <p class="mt-1 text-xs text-muted">Order #{{ order.id.slice(-6).toUpperCase() }}</p>
                <ul class="mt-3 flex flex-wrap gap-2">
                  @for (line of order.lines; track line.menuItemId) { <li class="rounded-full bg-tile px-3 py-1 text-sm text-ink">{{ line.quantity }} × {{ line.name || 'Menu item' }}</li> }
                </ul>
              </div>
              <div class="flex shrink-0 items-center gap-3">
                @if (canCancel(order)) {
                  <button (click)="cancel(order)" [disabled]="cancelling() === order.id" class="rounded-full px-4 py-2 text-sm font-semibold text-tomato-ink ring-2 ring-inset ring-tomato transition hover:bg-tomato-soft disabled:opacity-50">{{ cancelling() === order.id ? 'Cancelling...' : 'Cancel order' }}</button>
                }
                <span class="rounded-full border-2 border-ink px-3 py-1 text-sm font-semibold text-ink" [class]="statusClass(order.status)">{{ statusText(order.status) }}</span>
              </div>
            </div>
          </article>
        } @empty {
          @if (!loading() && !error()) {
            <div class="rounded-2xl border-2 border-dashed border-ink/30 p-16 text-center">
              <p class="font-display text-xl font-bold text-ink">You have no orders yet.</p>
              <p class="mt-1 text-sm text-muted">Pick a dish and a pickup window on the menu; your order shows up here.</p>
            </div>
          }
        }
      </div>
    </main>
  `
})
export class MyOrdersPageComponent {
  private readonly canteen = inject(CanteenApiService);
  private readonly ordersApi = inject(OrdersApiService);
  private readonly student = inject(StudentIdentity);
  readonly orders = signal<StudentOrder[]>([]);
  readonly loading = signal(false);
  readonly cancelling = signal('');
  readonly message = signal('');
  readonly error = signal('');
  readonly day = signal<CanteenDay | null>(null);
  readonly back = output<void>();

  constructor() { this.loadOrders(); }

  /** Loads the canteen's day and the orders; a reload after a cancel keeps the cancel's message on screen. */
  loadOrders(clearMessages = true): void {
    this.loading.set(true);
    if (clearMessages) this.error.set('');
    forkJoin({ settings: this.canteen.getSettings(), orders: this.ordersApi.getStudentOrders(this.student.id) }).subscribe({
      next: ({ settings, orders }) => { this.day.set(canteenDay(settings)); this.orders.set(orders.items); this.loading.set(false); },
      error: (error: unknown) => { this.error.set(problemMessage(error, 'Orders could not be loaded. Please try again.')); this.loading.set(false); }
    });
  }

  /** A hint only (R2): the API refuses a late cancel with Order.CancelWindowClosed. */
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
    return status === 'Placed' ? 'bg-mustard' : status === 'PickedUp' ? 'bg-mint' : status === 'NoShow' ? 'bg-tomato' : 'bg-tile';
  }
}
