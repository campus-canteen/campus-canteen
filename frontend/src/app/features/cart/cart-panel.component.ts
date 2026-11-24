import { Component, computed, inject, input, output } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { CartStore } from '../../core/state/cart.store';
import { PickupSlot } from '../../core/models/api.models';
import { IconComponent } from '../../shared/icon.component';
import { ButtonComponent } from '../../shared/ui/button.component';
import { WindowSlotComponent } from '../../shared/ui/window-slot.component';
import { FOOD_FILL, foodTone } from '../../shared/ui/food';

/**
 * The cart as the student's ticket (D43): the dishes for the chosen menu day, the pickup windows as a timetable column
 * (R3, full ones disabled from the API's numbers), and the chosen pickup time set large.
 */
@Component({
  selector: 'cc-cart-panel',
  imports: [CurrencyPipe, IconComponent, ButtonComponent, WindowSlotComponent],
  template: `
    <aside class="rounded-lg border border-rim bg-surface p-4 text-fg shadow-lift md:p-6 lg:sticky lg:top-24">
      <div class="flex items-start justify-between">
        <div>
          <h2 class="font-display text-2xl font-bold leading-none">Your ticket</h2>
          <p class="mt-2 text-sm text-fg-muted">{{ dateLabel() ? 'Lunch on ' + dateLabel() : 'Choose a day' }}</p>
        </div>
        <span class="grid h-9 min-w-9 place-items-center rounded bg-action px-2 font-display font-bold text-on-action" aria-label="Items in the ticket">{{ cart.count() }}</span>
      </div>
      @if (cart.items().length === 0) {
        <div class="my-10 text-center">
          <div class="mx-auto grid h-12 w-12 place-items-center rounded border border-rim bg-sunken text-fg-muted"><cc-icon name="bag"></cc-icon></div>
          <p class="mt-4 font-semibold">Your cart is empty</p>
          <p class="mt-1 text-sm text-fg-muted">Add a dish from the menu to start your ticket.</p>
        </div>
      } @else {
        <ul class="mt-6 space-y-3">
          @for (item of cart.items(); track item.product.id) {
            <li class="flex items-center gap-3">
              <span class="h-8 w-1.5 shrink-0 rounded-sm" [class]="fill(item.product.category)" aria-hidden="true"></span>
              <div class="min-w-0 flex-1"><p class="truncate text-sm font-semibold">{{ item.product.name }}</p><p class="text-sm text-fg-muted">{{ item.product.price | currency:'RON ':'symbol':'1.2-2' }}</p></div>
              <div class="flex items-center gap-1 rounded border border-rim-strong">
                <button (click)="cart.decrement(item.product.id)" aria-label="One less" class="grid h-tap w-10 place-items-center rounded hover:bg-sunken"><cc-icon name="minus"></cc-icon></button>
                <span class="w-5 text-center font-display font-bold">{{ item.quantity }}</span>
                <button (click)="cart.add(item.product)" [disabled]="!cart.canAdd(item.product)" aria-label="One more" class="grid h-tap w-10 place-items-center rounded hover:bg-sunken disabled:text-rim-strong"><cc-icon name="plus"></cc-icon></button>
              </div>
            </li>
          }
        </ul>

        <div class="perforation -mx-6 mb-6 mt-6" aria-hidden="true"></div>

        <p class="text-sm font-semibold" id="pickup-title">Pickup window</p>
        <div class="mt-3 flex max-h-80 flex-col gap-1.5 overflow-y-auto pr-1" role="group" aria-labelledby="pickup-title">
          @for (slot of slots(); track slot.id) {
            <button ccWindowSlot [start]="slot.start" [end]="slot.end" [capacity]="slot.capacity" [booked]="slot.booked"
              [selected]="slot.start === selectedSlot()" (click)="slotChange.emit(slot.start)"></button>
          }
        </div>

        <div class="mt-6 flex items-end justify-between">
          @if (chosen(); as slot) {
            <p class="font-display text-6xl font-bold leading-none">{{ slot.start.slice(0, 5) }}</p>
            <p class="pb-1 text-right text-sm text-fg-muted">until {{ slot.end.slice(0, 5) }}<br><span class="font-display text-base font-bold text-fg">{{ cart.total() | currency:'RON ':'symbol':'1.2-2' }}</span></p>
          } @else {
            <p class="text-sm font-semibold">Every pickup window is full</p>
          }
        </div>

        <button ccButton size="lg" (click)="checkout.emit()" [disabled]="disabled() || !selectedSlot()" class="mt-6 w-full">Place pre-order</button>
      }
    </aside>
  `,
  styles: `:host { display:block; }`
})
export class CartPanelComponent {
  readonly cart = inject(CartStore);
  readonly slots = input<PickupSlot[]>([]);
  readonly selectedSlot = input('');
  readonly dateLabel = input('');
  readonly disabled = input(false);
  readonly slotChange = output<string>();
  readonly checkout = output<void>();
  readonly chosen = computed(() => this.slots().find(slot => slot.start === this.selectedSlot()) ?? null);

  fill(category: string): string {
    return FOOD_FILL[foodTone(category)];
  }
}
