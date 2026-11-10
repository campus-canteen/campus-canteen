import { Component, computed, inject, input, output, signal, ChangeDetectionStrategy } from '@angular/core';
import { PlaceOrderResponse } from '../../core/models/api.models';
import { CanteenApiService } from '../../core/api/canteen-api.service';
import { CanteenDay, canteenDay, formatMenuDate } from '../../core/time/canteen-time';
import { IconComponent } from '../../shared/icon.component';

@Component({
  selector: 'cc-order-confirmation',
  standalone: true,
  imports: [IconComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <main class="grid min-h-[calc(100vh-6rem)] place-items-center px-12 py-16">
      <section class="w-[560px] rounded-3xl bg-white p-12 text-center shadow-panel">
        <div class="mx-auto grid h-20 w-20 place-items-center rounded-full bg-emerald-50 text-emerald-500"><cc-icon name="check" class="h-9 w-9"></cc-icon></div>
        <p class="mt-7 text-xs font-bold uppercase tracking-[.18em] text-emerald-600">Order confirmed</p>
        <h1 class="mt-2 text-3xl font-extrabold tracking-tight text-ink">Lunch is on its way.</h1>
        <p class="mx-auto mt-3 max-w-sm text-sm leading-6 text-muted">Your pre-order has been sent to the canteen kitchen. You can cancel it in My orders{{ canteen() ? ' until ' + canteen()!.cutoff : '' }} on {{ day() }}.</p>
        <div class="mt-9 rounded-2xl bg-canvas p-5 text-left">
          <div class="flex justify-between"><span class="text-sm text-muted">Order number</span><strong class="font-mono text-sm text-ink">#{{ order().id.slice(-6).toUpperCase() }}</strong></div>
          <div class="mt-4 flex justify-between"><span class="text-sm text-muted">Pickup window</span><strong class="text-sm text-ink">{{ order().pickupStart.slice(0, 5) }} · {{ day() }}</strong></div>
        </div>
        <div class="mt-8 grid grid-cols-2 gap-3">
          <button (click)="orders.emit()" class="h-12 rounded-xl border border-slate-200 text-sm font-bold text-ink transition hover:border-brand hover:text-brand">My orders</button>
          <button (click)="back.emit()" class="h-12 rounded-xl bg-ink text-sm font-bold text-white transition hover:bg-slate-700">Back to menu</button>
        </div>
      </section>
    </main>
  `
})
export class OrderConfirmationComponent {
  readonly order = input.required<PlaceOrderResponse>();
  readonly back = output<void>();
  readonly orders = output<void>();
  readonly canteen = signal<CanteenDay | null>(null);
  readonly day = computed(() => this.order().menuDate === this.canteen()?.today ? 'today' : formatMenuDate(this.order().menuDate));

  constructor() {
    // Only for the wording ("today", the cutoff): when it fails, the date and no cutoff are shown.
    inject(CanteenApiService).getSettings().subscribe({ next: settings => this.canteen.set(canteenDay(settings)), error: () => undefined });
  }
}
