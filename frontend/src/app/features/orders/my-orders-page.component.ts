import { Component, inject, output, signal } from '@angular/core';
import { catchError, of } from 'rxjs';
import { OrdersApiService } from '../../core/api/orders-api.service';
import { StudentOrder } from '../../core/models/api.models';

@Component({
  selector: 'cc-my-orders-page',
  standalone: true,
  template: `
    <main class="mx-auto max-w-[1200px] px-12 py-10">
      <div class="flex items-end justify-between">
        <div><p class="text-sm font-bold uppercase tracking-[.16em] text-brand">Student workspace</p><h1 class="mt-2 text-4xl font-extrabold tracking-[-.03em] text-ink">My orders</h1><p class="mt-3 text-sm text-muted">Review your pre-orders and pickup details.</p></div>
        <button (click)="back.emit()" class="mr-3 rounded-xl border border-slate-200 px-5 py-3 text-sm font-bold text-ink transition hover:border-brand hover:text-brand">Back to menu</button>
        <button (click)="loadOrders()" [disabled]="loading()" class="rounded-xl bg-ink px-5 py-3 text-sm font-bold text-white transition hover:bg-slate-700 disabled:opacity-50">{{ loading() ? 'Refreshing...' : 'Refresh orders' }}</button>
      </div>
      @if (error()) { <div class="mt-8 rounded-2xl border border-red-100 bg-red-50 p-5 text-sm font-semibold text-red-700">{{ error() }}</div> }
      <div class="mt-8 space-y-4">
        @for (order of orders(); track order.id) {
          <article class="rounded-2xl bg-white p-6 shadow-card">
            <div class="flex items-center justify-between border-b border-slate-100 pb-5">
              <div><p class="font-mono text-xs font-bold uppercase tracking-wider text-muted">#{{ order.id.slice(-6).toUpperCase() }}</p><p class="mt-2 text-lg font-extrabold text-ink">{{ order.menuDate }} · pickup {{ order.pickupStart.slice(0, 5) }}–{{ order.pickupEnd.slice(0, 5) }}</p></div>
              <span class="rounded-full px-3 py-2 text-xs font-extrabold" [class]="statusClass(order.status)">{{ order.status }}</span>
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
  private readonly ordersApi = inject(OrdersApiService);
  readonly orders = signal<StudentOrder[]>([]);
  readonly loading = signal(false);
  readonly error = signal('');
  private readonly studentId = '11111111-1111-1111-1111-111111111111';
  readonly back = output<void>();

  constructor() { this.loadOrders(); }

  loadOrders(): void {
    this.loading.set(true);
    this.error.set('');
    this.ordersApi.getStudentOrders(this.studentId).pipe(
      catchError(() => {
        this.error.set('Orders could not be loaded. Please try again.');
        return of({ items: [], page: 1, pageSize: 20, totalCount: 0 });
      })
    ).subscribe(response => {
      this.orders.set(response.items);
      this.loading.set(false);
    });
  }

  statusClass(status: string): string {
    return status === 'Placed'
      ? 'bg-orange-50 text-brand'
      : status === 'PickedUp'
        ? 'bg-emerald-50 text-emerald-700'
        : 'bg-slate-100 text-slate-600';
  }
}
