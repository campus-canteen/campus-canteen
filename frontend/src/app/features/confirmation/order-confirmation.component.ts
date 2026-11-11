import { Component, computed, inject, input, output, signal } from '@angular/core';
import { PlaceOrderResponse } from '../../core/models/api.models';
import { CanteenApiService } from '../../core/api/canteen-api.service';
import { CanteenDay, canteenDay, formatMenuDate } from '../../core/time/canteen-time';
import { IconComponent } from '../../shared/icon.component';

/** The order placed: the meal ticket's tear-off stub, with the pickup time large (README §8.5). */
@Component({
  selector: 'cc-order-confirmation',
  imports: [IconComponent],
  template: `
    <main class="grid min-h-[calc(100vh-5rem)] place-items-center px-12 py-16">
      <section class="w-[520px] rounded-3xl border-2 border-ink bg-tray p-10 text-white shadow-flat">
        <div class="flex items-center gap-4">
          <span class="grid h-12 w-12 place-items-center rounded-full border-2 border-ink bg-mint text-ink"><cc-icon name="check" class="h-6 w-6"></cc-icon></span>
          <div>
            <h1 class="font-display text-3xl font-extrabold leading-tight">Lunch is on its way.</h1>
            <p class="text-sm text-white/80">Order {{ number() }} is with the kitchen.</p>
          </div>
        </div>
        <div class="perforation -mx-10 mb-6 mt-7" aria-hidden="true"></div>
        <p class="text-sm font-semibold">Pick it up {{ day() }}</p>
        <p class="mt-1 font-display text-7xl font-extrabold leading-none tracking-tight">{{ order().pickupStart.slice(0, 5) }}</p>
        <p class="mt-6 max-w-sm text-sm leading-6 text-white/85">Changed your mind? Cancel it in My orders{{ canteen() ? ' until ' + canteen()!.cutoff : '' }} on {{ day() }}.</p>
        <div class="mt-8 grid grid-cols-2 gap-3">
          <button (click)="orders.emit()" class="h-12 rounded-full border-2 border-white/40 text-sm font-semibold transition hover:border-white">My orders</button>
          <button (click)="back.emit()" class="h-12 rounded-full border-2 border-ink bg-mustard text-sm font-semibold text-ink transition hover:bg-white">Back to menu</button>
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
  readonly number = computed(() => `#${this.order().id.slice(-6).toUpperCase()}`);

  constructor() {
    // Only for the wording ("today", the cutoff): when it fails, the date and no cutoff are shown.
    inject(CanteenApiService).getSettings().subscribe({ next: settings => this.canteen.set(canteenDay(settings)), error: () => undefined });
  }
}
