import { Component, inject } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { CartStore } from '../../core/state/cart.store';
import { formatMenuDate } from '../../core/time/canteen-time';
import { ButtonComponent } from '../../shared/ui/button.component';
import { FOOD_FILL, foodTone } from '../../shared/ui/food';

/**
 * The ticket as a place of its own (a phone's bottom bar item): what is in the cart, kept across pages by `CartStore`.
 * The pickup window and placing the order stay on the menu, next to the windows' live numbers, until A3 turns the
 * ticket into a bottom sheet.
 */
@Component({
  selector: 'cc-ticket-page',
  imports: [CurrencyPipe, RouterLink, ButtonComponent],
  template: `
    <main class="mx-auto max-w-2xl px-4 py-8 md:px-8 md:py-12">
      <h1 class="font-display text-4xl font-bold text-fg md:text-5xl">Your ticket</h1>
      @if (cart.items().length === 0) {
        <div class="mt-8 rounded-lg border border-dashed border-rim-strong bg-surface p-6">
          <p class="font-display text-xl font-bold text-fg">Your ticket is empty</p>
          <p class="mt-1 text-sm text-fg-muted">Add a dish from the menu to start it.</p>
          <a ccButton variant="secondary" routerLink="/" class="mt-5 no-underline">Go to the menu</a>
        </div>
      } @else {
        <section class="mt-8 rounded-lg border border-rim bg-surface p-4 md:p-6" aria-labelledby="ticket-day">
          <p id="ticket-day" class="text-sm text-fg-muted">Lunch on <span class="font-display font-bold text-fg">{{ date(cart.date()) }}</span></p>
          <ul class="mt-4 divide-y divide-rim">
            @for (item of cart.items(); track item.product.id) {
              <li class="flex items-center gap-3 py-3">
                <span class="h-8 w-1.5 shrink-0 rounded-sm" [class]="fill(item.product.category)" aria-hidden="true"></span>
                <span class="min-w-0 flex-1 truncate text-base font-semibold text-fg">{{ item.product.name }}</span>
                <span class="font-display text-base font-bold text-fg">{{ item.quantity }} ×</span>
                <span class="w-24 text-right font-display text-base text-fg-muted">{{ item.product.price | currency:'RON ':'symbol':'1.2-2' }}</span>
              </li>
            }
          </ul>
          <p class="mt-4 flex items-baseline justify-between border-t border-dashed border-rim-strong pt-4 text-base font-semibold text-fg">
            Total <span class="font-display text-2xl font-bold">{{ cart.total() | currency:'RON ':'symbol':'1.2-2' }}</span>
          </p>
        </section>
        <a ccButton size="lg" routerLink="/" class="mt-6 w-full no-underline">Choose a pickup window on the menu</a>
      }
    </main>
  `
})
export class TicketPageComponent {
  readonly cart = inject(CartStore);
  readonly date = (date: string) => date ? formatMenuDate(date) : '';
  fill(category: string): string { return FOOD_FILL[foodTone(category)]; }
}
