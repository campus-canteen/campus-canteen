import { Component, inject, output, signal, ChangeDetectionStrategy } from '@angular/core';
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
  standalone: true,
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <main class="mx-auto max-w-[1200px] px-12 py-10">
      <div class="flex items-end justify-between">
        <div><p class="text-sm font-bold uppercase tracking-[.16em] text-brand">Student workspace</p><h1 class="mt-2 text-4xl font-extrabold tracking-[-.03em] text-ink">My orders</h1><p class="mt-3 text-sm text-muted">Review your pre-orders and pickup details. @if (day(); as canteen) {An order can be cancelled until {{ canteen.cutoff }} on its menu day.}</p></div>
        <div class="flex items-center gap-3">
          <button (click)="back.emit()" class="rounded-xl border border-slate-200 px-5 py-3 text-sm font-bold text-ink transition hover:border-brand hover:text-brand">Back to menu</button>
          <button (click)="loadOrders()" [disabled]="loading()" class="rounded-xl bg-ink px-5 py-3 text-sm font-bold text-white transition hover:bg-slate-700 disabled:opacity-50">{{ loading() ? 'Refreshing...' : 'Refresh orders' }}</button>
        </div>
      </div>
      @if (message()) { <div class="mt-8 rounded-2xl border border-emerald-100 bg-emerald-50 p-5 text-sm font-semibold text-emerald-700">{{ message() }}</div> }
      @if (error()) { <div class="mt-8 rounded-2xl border border-red-100 bg-red-50 p-5 text-sm font-semibold text-red-700">{{ error() }}</div> }
      <div class="mt-8 space-y-4">
        @for (order of orders(); track order.id) {
          <article class="rounded-2xl bg-white p-6 shadow-card">
            <div class="flex items-center justify-between border-b border-slate-100 pb-5">
              <div><p class="font-mono text-xs font-bold uppercase tracking-wider text-muted">#{{ order.id.slice(-6).toUpperCase() }}</p><p class="mt-2 text-lg font-extrabold text-ink">{{ dateLabel(order.menuDate) }} · pickup {{ order.pickupStart.slice(0, 5) }}–{{ order.pickupEnd.slice(0, 5) }}</p></div>
              <div class="flex items-center gap-3">
                @if (canCancel(order)) {
                  <button (click)="cancel(order)" [disabled]="cancelling() === order.id" class="rounded-xl border border-red-100 px-4 py-2 text-xs font-bold text-red-700 transition hover:bg-red-50 disabled:opacity-50">{{ cancelling() === order.id ? 'Cancelling...' : 'Cancel order' }}</button>
                }
                <span class="rounded-full px-3 py-2 text-xs font-extrabold" [class]="statusClass(order.status)">{{ statusText(order.status) }}</span>
              </div>
            </div>
            <div class="mt-5 grid grid-cols-2 gap-3">
              @for (line of order.lines; track line.menuItemId) { <div class="flex items-center justify-between rounded-xl bg-canvas px-4 py-3 text-sm"><span class="font-semibold text-ink">{{ line.name || 'Menu item' }}</span><span class="font-bold text-muted">×{{ line.quantity }}</span></div> }
            </div>
          </article>
        } @empty {
          @if (!loading() && !error()) { <div class="rounded-2xl bg-white p-16 text-center text-muted">You have no orders yet.</div> }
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
    return status === 'Placed'
      ? 'bg-orange-50 text-brand'
      : status === 'PickedUp'
        ? 'bg-emerald-50 text-emerald-700'
        : 'bg-slate-100 text-slate-600';
  }
}
