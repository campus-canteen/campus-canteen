import { Component, computed, inject, input, output } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { CartStore } from '../../core/state/cart.store';
import { PickupSlot } from '../../core/models/api.models';
import { IconComponent } from '../../shared/icon.component';
import { DishArtComponent } from '../../shared/dish-art.component';

/**
 * The cart as a canteen meal ticket (README §8.5: the page's one bold element): the dishes for the chosen menu day, the
 * pickup window the student picks (R3, full ones disabled from the API's numbers), and the pickup time set large.
 */
@Component({
  selector: 'cc-cart-panel',
  imports: [CurrencyPipe, IconComponent, DishArtComponent],
  template: `
    <aside class="sticky top-8 rounded-3xl border-2 border-ink bg-tray p-7 text-white shadow-flat">
      <div class="flex items-start justify-between">
        <div>
          <h2 class="font-display text-3xl font-extrabold leading-none">Your ticket</h2>
          <p class="mt-2 text-sm text-white/80">{{ dateLabel() ? 'Lunch on ' + dateLabel() : 'Choose a day' }}</p>
        </div>
        <span class="grid h-9 min-w-9 place-items-center rounded-full border-2 border-ink bg-mustard px-2 font-display font-bold text-ink" aria-label="Items in the ticket">{{ cart.count() }}</span>
      </div>
      @if (cart.items().length === 0) {
        <div class="my-10 text-center">
          <div class="mx-auto grid h-14 w-14 place-items-center rounded-2xl bg-white/15"><cc-icon name="bag"></cc-icon></div>
          <p class="mt-4 font-semibold">Your cart is empty</p>
          <p class="mt-1 text-sm text-white/80">Add a dish from the menu to start your ticket.</p>
        </div>
      } @else {
        <ul class="mt-6 space-y-4">
          @for (item of cart.items(); track item.product.id) {
            <li class="flex items-center gap-3">
              <cc-dish-art class="h-11 w-14 shrink-0 overflow-hidden rounded-lg border-2 border-ink" [id]="item.product.id" [category]="item.product.category"></cc-dish-art>
              <div class="min-w-0 flex-1"><p class="truncate text-sm font-semibold">{{ item.product.name }}</p><p class="text-xs text-white/80">{{ item.product.price | currency:'RON ':'symbol':'1.2-2' }}</p></div>
              <div class="flex items-center gap-1 rounded-full bg-white/15 p-1">
                <button (click)="cart.decrement(item.product.id)" aria-label="One less" class="grid h-7 w-7 place-items-center rounded-full hover:bg-white/20"><cc-icon name="minus"></cc-icon></button>
                <span class="w-5 text-center text-sm font-semibold">{{ item.quantity }}</span>
                <button (click)="cart.add(item.product)" [disabled]="!cart.canAdd(item.product)" aria-label="One more" class="grid h-7 w-7 place-items-center rounded-full hover:bg-white/20 disabled:opacity-30"><cc-icon name="plus"></cc-icon></button>
              </div>
            </li>
          }
        </ul>

        <div class="perforation -mx-7 mb-6 mt-7" aria-hidden="true"></div>

        <p class="text-sm font-semibold">Pickup window</p>
        <div class="mt-3 grid grid-cols-4 gap-2">
          @for (slot of slots(); track slot.id) {
            <button (click)="slotChange.emit(slot.start)" [disabled]="slot.booked >= slot.capacity" [class]="slotClass(slot)"
              [attr.aria-pressed]="slot.start === selectedSlot()">
              <span class="block text-sm font-semibold">{{ slot.start.slice(0, 5) }}</span>
              <span class="block text-[11px]">{{ slot.booked >= slot.capacity ? 'full' : (slot.capacity - slot.booked) + ' left' }}</span>
            </button>
          }
        </div>

        <div class="mt-6 flex items-end justify-between">
          @if (chosen(); as slot) {
            <p class="font-display text-6xl font-extrabold leading-none tracking-tight">{{ slot.start.slice(0, 5) }}</p>
            <p class="pb-1 text-right text-sm text-white/80">until {{ slot.end.slice(0, 5) }}<br>{{ cart.total() | currency:'RON ':'symbol':'1.2-2' }}</p>
          } @else {
            <p class="text-sm font-semibold">Every pickup window is full</p>
          }
        </div>

        <button (click)="checkout.emit()" [disabled]="disabled() || !selectedSlot()"
          class="mt-6 h-14 w-full rounded-full border-2 border-ink bg-mustard font-display text-lg font-bold text-ink transition hover:bg-white active:translate-y-px disabled:border-white/30 disabled:bg-white/20 disabled:text-white/80">Place pre-order</button>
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

  slotClass(slot: PickupSlot): string {
    const base = 'rounded-xl border-2 px-1 py-2 text-center transition disabled:border-transparent disabled:bg-white/5 disabled:text-white/50';
    return slot.start === this.selectedSlot() ? `${base} border-ink bg-mustard text-ink` : `${base} border-white/30 bg-white/10 text-white hover:border-white`;
  }
}
