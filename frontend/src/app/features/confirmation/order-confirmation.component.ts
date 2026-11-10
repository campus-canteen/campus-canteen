import { Component, input, output } from '@angular/core';
import { PlaceOrderResponse } from '../../core/models/api.models';
import { IconComponent } from '../../shared/icon.component';

@Component({
  selector: 'cc-order-confirmation',
  standalone: true,
  imports: [IconComponent],
  template: `
    <main class="grid min-h-[calc(100vh-6rem)] place-items-center px-12 py-16">
      <section class="w-[560px] rounded-3xl bg-white p-12 text-center shadow-panel">
        <div class="mx-auto grid h-20 w-20 place-items-center rounded-full bg-emerald-50 text-emerald-500"><cc-icon name="check" class="h-9 w-9"></cc-icon></div>
        <p class="mt-7 text-xs font-bold uppercase tracking-[.18em] text-emerald-600">Order confirmed</p>
        <h1 class="mt-2 text-3xl font-extrabold tracking-tight text-ink">Lunch is on its way.</h1>
        <p class="mx-auto mt-3 max-w-sm text-sm leading-6 text-muted">Your pre-order has been sent to the canteen kitchen. See you at pickup.</p>
        <div class="mt-9 rounded-2xl bg-canvas p-5 text-left"><div class="flex justify-between"><span class="text-sm text-muted">Order number</span><strong class="font-mono text-sm text-ink">#{{ order().id.slice(-6).toUpperCase() }}</strong></div><div class="mt-4 flex justify-between"><span class="text-sm text-muted">Pickup window</span><strong class="text-sm text-ink">{{ order().pickupStart.slice(0, 5) }} · Today</strong></div></div>
        <button (click)="back.emit()" class="mt-8 h-12 w-full rounded-xl border border-slate-200 text-sm font-bold text-ink transition hover:border-brand hover:text-brand">Back to menu</button>
      </section>
    </main>
  `
})
export class OrderConfirmationComponent {
  readonly order = input.required<PlaceOrderResponse>();
  readonly back = output<void>();
}
