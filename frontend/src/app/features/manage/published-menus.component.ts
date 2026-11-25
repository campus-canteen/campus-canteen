import { Component, computed, input, output, signal } from '@angular/core';
import { DailyMenu, Product } from '../../core/models/api.models';
import { CanteenDay, formatMenuDate, isClosed, PickupWindow } from '../../core/time/canteen-time';
import { ButtonComponent } from '../../shared/ui/button.component';
import { FOOD_FILL, foodTone } from '../../shared/ui/food';
import { servingLine } from '../menu/serving-line';
import { MenuEditorComponent } from './menu-editor.component';

/** A dish on a published menu: its name (joined from the dishes), portions ordered of those cooked. */
export interface PublishedDish { menuItemId: string; name: string; category: string; ordered: number; total: number }

/** A published menu as its card shows it. */
export interface PublishedMenuCard {
  menu: DailyMenu;
  label: string;
  locked: boolean;
  dishes: PublishedDish[];
}

/** An entry whose dish is not among the active dishes: a deactivated dish, which stays on its menus. */
const DEACTIVATED = 'A deactivated dish';

/**
 * The published menus from the canteen's today on (D11), a card each: the dishes with portions ordered of cooked, the
 * windows with places booked of capacity, and whether the menu is still open. *Locked* once its day is closed by the
 * API's clock is a hint only: the API decides (R14). *Edit* opens the editor in the card, one menu at a time; Delete
 * asks once more on the card and the page sends it.
 */
@Component({
  selector: 'cc-published-menus',
  imports: [ButtonComponent, MenuEditorComponent],
  template: `
    @if (cards().length) {
      <ul class="mt-5 grid grid-cols-1 gap-4 xl:grid-cols-2" aria-label="Published menus">
        @for (card of cards(); track card.menu.id) {
          <li class="flex flex-col rounded-lg border border-rim bg-canvas p-4 md:p-5" [attr.data-menu-date]="card.menu.date">
            <div class="flex flex-wrap items-baseline justify-between gap-2">
              <h3 class="font-display text-xl font-bold text-fg">{{ card.label }}</h3>
              @if (card.locked) {
                <span class="rounded bg-closed-soft px-2 py-0.5 text-sm font-semibold text-closed">Locked</span>
              } @else {
                <span class="rounded bg-sunken px-2 py-0.5 text-sm font-semibold text-fg">Open</span>
              }
            </div>

            @if (editing() === card.menu.id) {
              <cc-menu-editor [menu]="card.menu" [label]="card.label" [products]="products()" [defaultWindows]="defaultWindows()"
                [defaultPortions]="defaultPortions()" [defaultCapacity]="defaultCapacity()" (saved)="done($event)" (cancelled)="editing.set('')" />
            } @else {
              <h4 class="mt-4 text-sm font-semibold text-fg-muted">Dishes, portions ordered of cooked</h4>
              <ul class="mt-2 grid gap-1" [attr.aria-label]="'Dishes of ' + card.label">
                @for (dish of card.dishes; track dish.menuItemId) {
                  <li class="flex items-baseline justify-between gap-3 text-sm text-fg">
                    <span class="flex min-w-0 items-baseline gap-2">
                      <span class="h-2.5 w-2.5 shrink-0 rounded-sm" [class]="fill(dish.category)" aria-hidden="true"></span>
                      <span class="min-w-0 break-words">{{ dish.name }}</span>
                    </span>
                    <span class="shrink-0 whitespace-nowrap"><span class="font-display font-semibold">{{ dish.ordered }}</span> of <span class="font-display">{{ dish.total }}</span></span>
                  </li>
                }
              </ul>

              <h4 class="mt-4 text-sm font-semibold text-fg-muted">Pickup windows, places booked</h4>
              <ul class="mt-2 grid grid-cols-2 gap-x-6 gap-y-1 sm:grid-cols-3" [attr.aria-label]="'Pickup windows of ' + card.label">
                @for (slot of card.menu.slots; track slot.id) {
                  <li class="flex items-baseline justify-between gap-2 text-sm text-fg">
                    <span class="font-display">{{ slot.start.slice(0, 5) }}</span>
                    <span class="whitespace-nowrap"><span class="font-display font-semibold">{{ slot.booked }}</span> of <span class="font-display">{{ slot.capacity }}</span></span>
                  </li>
                }
              </ul>

              @if (!card.locked) {
                <div class="mt-auto flex flex-wrap items-center justify-end gap-2 pt-5">
                  @if (confirming() === card.menu.id) {
                    <span class="text-sm font-semibold text-fg">Delete this menu for good?</span>
                    <button ccButton variant="danger" type="button" [disabled]="busy() === card.menu.id" (click)="confirm(card.menu)" [attr.aria-label]="'Confirm delete of the menu of ' + card.label">Confirm delete</button>
                    <button ccButton variant="quiet" type="button" (click)="confirming.set('')">Keep</button>
                  } @else {
                    <button ccButton variant="secondary" type="button" [disabled]="busy() === card.menu.id" (click)="edit(card.menu.id)" [attr.aria-label]="'Edit the menu of ' + card.label">Edit</button>
                    <button ccButton variant="quiet" type="button" [disabled]="busy() === card.menu.id" (click)="confirming.set(card.menu.id)" [attr.aria-label]="'Delete the menu of ' + card.label">Delete</button>
                  }
                </div>
              }
            }
          </li>
        }
      </ul>
    } @else if (!loading()) {
      <p class="mt-5 rounded border border-dashed border-rim-strong p-6 text-center text-sm text-fg-muted">No menu is published from today on. Publish one above.</p>
    }
  `
})
export class PublishedMenusComponent {
  readonly menus = input.required<DailyMenu[]>();
  /** The active dishes, for names and categories. */
  readonly products = input.required<Product[]>();
  /** The canteen's day from the API; null until it loads, and then nothing is locked. */
  readonly day = input<CanteenDay | null>(null);
  readonly loading = input(false);
  /** The menu whose delete is running. */
  readonly busy = input('');
  /** For the editor: the default windows (D3) and the publish form's portions and places. */
  readonly defaultWindows = input<PickupWindow[]>([]);
  readonly defaultPortions = input(20);
  readonly defaultCapacity = input(20);
  readonly delete = output<DailyMenu>();
  /** A menu the editor saved, as the API returned it. */
  readonly saved = output<DailyMenu>();

  /** The menu whose delete waits for a second click. */
  readonly confirming = signal('');

  readonly cards = computed<PublishedMenuCard[]>(() => {
    const day = this.day();
    return [...this.menus()]
      .sort((a, b) => a.date.localeCompare(b.date))
      .map(menu => ({ menu, label: this.label(menu.date, day), locked: !!day && isClosed(menu.date, day), dishes: this.dishesOf(menu) }));
  });

  fill(category: string): string {
    return FOOD_FILL[foodTone(category)];
  }

  /** The menu being edited: one at a time. */
  readonly editing = signal('');

  edit(id: string): void {
    this.confirming.set('');
    this.editing.set(id);
  }

  done(menu: DailyMenu): void {
    this.editing.set('');
    this.saved.emit(menu);
  }

  confirm(menu: DailyMenu): void {
    this.confirming.set('');
    this.delete.emit(menu);
  }

  private label(date: string, day: CanteenDay | null): string {
    return day?.today === date ? `Today, ${formatMenuDate(date)}` : formatMenuDate(date);
  }

  /** The menu's dishes in serving-line order; a deactivated dish has no name here, so it comes last under a plain label. */
  private dishesOf(menu: DailyMenu): PublishedDish[] {
    const byId = new Map(this.products().map(product => [product.id, product]));
    const known = menu.entries.flatMap(entry => {
      const product = byId.get(entry.menuItemId);
      return product ? [{ ...product, portionsLeft: entry.portionsLeft, portionsTotal: entry.portionsTotal }] : [];
    });
    const named = servingLine(known).flatMap(group => group.dishes)
      .map(dish => ({ menuItemId: dish.id, name: dish.name, category: dish.category, ordered: dish.portionsTotal - dish.portionsLeft, total: dish.portionsTotal }));
    const unnamed = menu.entries.filter(entry => !byId.has(entry.menuItemId))
      .map(entry => ({ menuItemId: entry.menuItemId, name: DEACTIVATED, category: '', ordered: entry.portionsTotal - entry.portionsLeft, total: entry.portionsTotal }));
    return [...named, ...unnamed];
  }
}
