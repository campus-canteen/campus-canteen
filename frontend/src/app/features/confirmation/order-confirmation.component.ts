import { Component, computed, inject, input, output, signal } from '@angular/core';
import { PlaceOrderResponse } from '../../core/models/api.models';
import { CanteenApiService } from '../../core/api/canteen-api.service';
import { CanteenDay, canteenDay, formatMenuDate } from '../../core/time/canteen-time';
import { IconComponent } from '../../shared/icon.component';
import { ButtonComponent } from '../../shared/ui/button.component';

/** The order placed: the ticket's tear-off stub, with the pickup time large (README §8.5). */
@Component({
  selector: 'cc-order-confirmation',
  imports: [IconComponent, ButtonComponent],
  template: `
    <main class="grid min-h-[calc(100vh-4rem)] place-items-center px-12 py-16">
      <section class="w-[520px] rounded-lg border border-rim bg-surface p-10 text-fg shadow-lift">
        <div class="flex items-center gap-4">
          <span class="grid h-12 w-12 place-items-center rounded bg-ok-soft text-ok"><cc-icon name="check" class="h-6 w-6"></cc-icon></span>
          <div>
            <h1 class="font-display text-3xl font-bold leading-tight">Lunch is on its way.</h1>
            <p class="text-sm text-fg-muted">Order <span class="font-display font-bold text-fg">{{ number() }}</span> is with the kitchen.</p>
          </div>
        </div>
        <div class="perforation -mx-10 mb-6 mt-7" aria-hidden="true"></div>
        <p class="text-sm font-semibold">Pick it up {{ day() }}</p>
        <p class="mt-1 font-display text-7xl font-bold leading-none">{{ order().pickupStart.slice(0, 5) }}</p>
        <p class="mt-6 max-w-sm text-sm leading-6 text-fg-muted">Changed your mind? Cancel it in My orders{{ canteen() ? ' until ' + canteen()!.cutoff : '' }} on {{ day() }}.</p>
        <div class="mt-8 grid grid-cols-2 gap-3">
          <button ccButton variant="secondary" (click)="orders.emit()">My orders</button>
          <button ccButton (click)="back.emit()">Back to menu</button>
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
