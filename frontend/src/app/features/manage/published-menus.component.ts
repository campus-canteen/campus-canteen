import { Component, computed, input, output, signal } from '@angular/core';
import { DailyMenu, Product } from '../../core/models/api.models';
import { CsvColumn, csvFileName, csvTable } from '../../core/export/csv';
import { CanteenDay, formatMenuDate, isClosed, PickupWindow } from '../../core/time/canteen-time';
import { IconComponent } from '../../shared/icon.component';
import { ButtonComponent } from '../../shared/ui/button.component';
import { ExportCsvComponent } from '../../shared/ui/export-csv.component';
import { FOOD_FILL, foodTone } from '../../shared/ui/food';
import { TableComponent, TableFrameComponent } from '../../shared/ui/table.component';
import { servingLine } from '../menu/serving-line';
import { MenuEditorComponent } from './menu-editor.component';

/** A dish on a published menu: its name (joined from the dishes), portions ordered of those cooked. */
export interface PublishedDish { menuItemId: string; name: string; category: string; ordered: number; total: number }

/** A published menu as its row shows it: the places booked over all its windows, of those offered. */
export interface PublishedMenuRow {
  menu: DailyMenu;
  label: string;
  locked: boolean;
  dishes: PublishedDish[];
  booked: number;
  places: number;
}

/** A row of the export: one dish of one menu. */
interface MenuDishRow { date: string; dish: PublishedDish }

const MENU_CSV: readonly CsvColumn<MenuDishRow>[] = [
  { header: 'Date', value: row => row.date },
  { header: 'Dish', value: row => row.dish.name },
  { header: 'Category', value: row => row.dish.category },
  { header: 'Ordered', value: row => row.dish.ordered },
  { header: 'Cooked', value: row => row.dish.total }
];

/** An entry whose dish is not among the active dishes: a deactivated dish, which stays on its menus. */
const DEACTIVATED = 'A deactivated dish';

/**
 * The published menus from the canteen's today on (D11), as a table (D51, UI4), one row group (`tbody`) per menu: the
 * dishes with portions ordered of cooked (and a small bar of the share), the windows (their count, the places booked
 * of those offered, each window in a `details`), and whether the menu is still open. *Locked* once its day is closed by
 * the API's clock is a hint only: the API decides (R14). *Edit* opens the editor in an expanded row under the menu's,
 * one menu at a time, and closes it again; Delete asks once more in the row and the page sends it. *Export CSV* saves
 * a row per menu and dish.
 */
@Component({
  selector: 'cc-published-menus',
  imports: [ButtonComponent, IconComponent, MenuEditorComponent, TableFrameComponent, TableComponent, ExportCsvComponent],
  template: `
    @if (rows().length) {
      <cc-table-frame class="mt-5" label="Published menus">
        <cc-export-csv ccTableToolbar class="ml-auto" [table]="csv()" />
        <table ccTable [stickyFirst]="true" data-menus>
          <thead>
            <tr>
              <th scope="col">Day</th>
              <th scope="col">Dishes, ordered of cooked</th>
              <th scope="col">Pickup windows</th>
              <th scope="col">State</th>
              <th scope="col"><span class="sr-only">Actions</span></th>
            </tr>
          </thead>
          @for (row of rows(); track row.menu.id) {
            <tbody [attr.data-menu-date]="row.menu.date">
              <tr>
                <td class="min-w-[8rem]"><span class="font-display text-base font-bold text-fg">{{ row.label }}</span></td>
                <td class="min-w-[14rem]">
                  <ul class="grid gap-1.5" [attr.aria-label]="'Dishes of ' + row.label">
                    @for (dish of row.dishes; track dish.menuItemId) {
                      <li>
                        <span class="flex items-baseline justify-between gap-3">
                          <span class="flex min-w-0 items-baseline gap-2">
                            <span class="h-2.5 w-2.5 shrink-0 rounded-sm" [class]="fill(dish.category)" aria-hidden="true"></span>
                            <span class="min-w-0 break-words">{{ dish.name }}</span>
                          </span>
                          <span class="shrink-0 whitespace-nowrap"><span class="font-display font-semibold">{{ dish.ordered }}</span> of <span class="font-display">{{ dish.total }}</span></span>
                        </span>
                        <!-- The share ordered, under the numbers it repeats: square at its base, 2 px at its free end. -->
                        <span class="mt-0.5 block h-1 bg-sunken" aria-hidden="true">
                          <span class="block h-full rounded-r-sm bg-chart-1" [style.width.%]="share(dish.ordered, dish.total)"></span>
                        </span>
                      </li>
                    }
                  </ul>
                </td>
                <td class="min-w-[10rem]">
                  <p class="whitespace-nowrap"><span class="font-display font-semibold">{{ row.menu.slots.length }}</span> {{ row.menu.slots.length === 1 ? 'window' : 'windows' }}</p>
                  <p class="whitespace-nowrap text-fg-muted"><span class="font-display font-semibold text-fg">{{ row.booked }}</span> of <span class="font-display">{{ row.places }}</span> places booked</p>
                  @if (row.menu.slots.length) {
                    <details class="group">
                      <summary class="inline-flex min-h-tap cursor-pointer items-center gap-1 font-semibold text-fg">Each window
                        <cc-icon name="chevron" class="transition-transform duration-quick ease-out group-open:rotate-180" />
                      </summary>
                      <ul class="grid gap-0.5 pb-1" [attr.aria-label]="'Pickup windows of ' + row.label">
                        @for (slot of row.menu.slots; track slot.id) {
                          <li class="flex items-baseline justify-between gap-4">
                            <span class="font-display">{{ slot.start.slice(0, 5) }}</span>
                            <span class="whitespace-nowrap"><span class="font-display font-semibold">{{ slot.booked }}</span> of <span class="font-display">{{ slot.capacity }}</span></span>
                          </li>
                        }
                      </ul>
                    </details>
                  }
                </td>
                <td class="whitespace-nowrap">
                  @if (row.locked) {
                    <span class="rounded bg-closed-soft px-2 py-0.5 font-semibold text-closed">Locked</span>
                  } @else {
                    <span class="rounded bg-sunken px-2 py-0.5 font-semibold text-fg">Open</span>
                  }
                </td>
                <td class="w-px">
                  @if (!row.locked) {
                    <div class="flex flex-nowrap items-center justify-end gap-2">
                      @if (confirming() === row.menu.id) {
                        <span class="whitespace-nowrap font-semibold text-fg">Delete for good?</span>
                        <button ccButton variant="danger" type="button" [disabled]="busy() === row.menu.id" (click)="confirm(row.menu)" [attr.aria-label]="'Confirm delete of the menu of ' + row.label">Confirm delete</button>
                        <button ccButton variant="quiet" type="button" (click)="confirming.set('')">Keep</button>
                      } @else {
                        <button ccButton variant="secondary" type="button" [disabled]="busy() === row.menu.id" (click)="toggleEdit(row.menu.id)"
                          [attr.aria-expanded]="editing() === row.menu.id" [attr.aria-label]="'Edit the menu of ' + row.label">Edit</button>
                        @if (editing() !== row.menu.id) {
                          <button ccButton variant="quiet" type="button" [disabled]="busy() === row.menu.id" (click)="confirming.set(row.menu.id)" [attr.aria-label]="'Delete the menu of ' + row.label">Delete</button>
                        }
                      }
                    </div>
                  }
                </td>
              </tr>
              @if (editing() === row.menu.id) {
                <tr data-menu-editor>
                  <td colspan="5" class="cc-expanded">
                    <div class="cc-expanded-body">
                      <cc-menu-editor [menu]="row.menu" [label]="row.label" [products]="products()" [defaultWindows]="defaultWindows()"
                        [defaultPortions]="defaultPortions()" [defaultCapacity]="defaultCapacity()" (saved)="done($event)" (cancelled)="editing.set('')" />
                    </div>
                  </td>
                </tr>
              }
            </tbody>
          }
        </table>
      </cc-table-frame>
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
  /** The menu being edited: one at a time. */
  readonly editing = signal('');

  readonly rows = computed<PublishedMenuRow[]>(() => {
    const day = this.day();
    return [...this.menus()]
      .sort((a, b) => a.date.localeCompare(b.date))
      .map(menu => ({
        menu,
        label: this.label(menu.date, day),
        locked: !!day && isClosed(menu.date, day),
        dishes: this.dishesOf(menu),
        booked: menu.slots.reduce((sum, slot) => sum + slot.booked, 0),
        places: menu.slots.reduce((sum, slot) => sum + slot.capacity, 0)
      }));
  });

  /** A row per menu and dish: the menus by date, each menu's dishes as the table lists them. */
  readonly csv = computed(() => {
    const rows = this.rows();
    const dishes = rows.flatMap(row => row.dishes.map(dish => ({ date: row.menu.date, dish })));
    return csvTable(csvFileName('published-menus', rows[0]?.menu.date, rows.at(-1)?.menu.date), MENU_CSV, dishes);
  });

  fill(category: string): string {
    return FOOD_FILL[foodTone(category)];
  }

  /** The share of a dish's portions ordered, in per cent, for its bar. */
  share(ordered: number, total: number): number {
    return total > 0 ? Math.min(100, (ordered / total) * 100) : 0;
  }

  /** *Edit* opens the menu's editor, or closes it when it is open (the button says which with `aria-expanded`). */
  toggleEdit(id: string): void {
    this.confirming.set('');
    this.editing.update(open => (open === id ? '' : id));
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
