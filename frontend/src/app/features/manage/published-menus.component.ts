import { Component, computed, input, output, signal } from '@angular/core';
import { DailyMenu, Product } from '../../core/models/api.models';
import { CsvColumn, csvFileName, csvTable } from '../../core/export/csv';
import { CanteenDay, dayLabel, isClosed, PickupWindow } from '../../core/time/canteen-time';
import { IconComponent } from '../../shared/icon.component';
import { ButtonComponent } from '../../shared/ui/button.component';
import { EmptyComponent } from '../../shared/ui/empty.component';
import { ExportCsvComponent } from '../../shared/ui/export-csv.component';
import { focusWhenRendered } from '../../shared/ui/focus';
import { FOOD_FILL, foodTone } from '../../shared/ui/food';
import { TableComponent, TableFrameComponent } from '../../shared/ui/table.component';
import { servingLine } from '../menu/serving-line';
import { MenuCopyComponent } from './menu-copy.component';
import { DEACTIVATED_DISH, MenuEditorComponent } from './menu-editor.component';

/** A dish on a published menu: its name (joined from the dishes), portions ordered of those cooked. */
export interface PublishedDish { menuItemId: string; name: string; category: string; ordered: number; total: number }

/** A published menu as its row shows it: the places booked over all its windows, of those offered. */
export interface PublishedMenuRow {
  menu: DailyMenu;
  label: string;
  locked: boolean;
  /** A past day's menu, loaded only to copy it (CP1): it can be copied, never edited or deleted, and is not exported. */
  past: boolean;
  dishes: PublishedDish[];
  booked: number;
  places: number;
}

/** A row of the export: one dish of one menu. */
interface MenuDishRow { date: string; dish: PublishedDish }

const MENU_CSV: readonly CsvColumn<MenuDishRow>[] = [
  { header: $localize`:@@menus.csv.date:Date`, value: row => row.date },
  { header: $localize`:@@dishes.dish:Dish`, value: row => row.dish.name },
  { header: $localize`:@@dishes.category:Category`, value: row => row.dish.category },
  { header: $localize`:@@manage.ordered:Ordered`, value: row => row.dish.ordered },
  { header: $localize`:@@manage.cooked:Cooked`, value: row => row.dish.total }
];

/** Accessible names that hold a dish, a day or a time, in the app's language (D57). */
const LABELS = {
  dishesOf: (day: string) => $localize`:@@menus.dishesOf:Dishes of ${day}:day:`,
  windowsOf: (day: string) => $localize`:@@menus.windowsOf:Pickup windows of ${day}:day:`,
  confirmDeleteOf: (day: string) => $localize`:@@menus.confirmDeleteOf:Confirm delete of the menu of ${day}:day:`,
  copyOf: (day: string) => $localize`:@@menus.copyOf:Copy to another day: the menu of ${day}:day:`,
  editOf: (day: string) => $localize`:@@menus.editOf:Edit the menu of ${day}:day:`,
  deleteOf: (day: string) => $localize`:@@menus.deleteOf:Delete the menu of ${day}:day:`,
  closeOf: (day: string) => $localize`:@@menus.closeOf:Close the menu of ${day}:day:`
};

/**
 * The published menus from the canteen's today on (D11), as a table (D51, UI4), one row group (`tbody`) per menu: the
 * dishes with portions ordered of cooked (and a small bar of the share), the windows (their count, the places booked
 * of those offered, each window in a `details`), and whether the menu is still open. *Locked* once its day is closed by
 * the API's clock is a hint only: the API decides (R14). *Edit* opens the editor in an expanded row under the menu's,
 * one menu at a time, and closes it again; Delete asks once more in the row and the page sends it. *Copy to…* (CP1),
 * on every menu, locked ones too, opens the copy form in the same expanded row. A past day's menu (`source`, loaded by
 * the page) shows first as a *Past* row that can only be copied. *Export CSV* saves a row per published menu and dish.
 */
@Component({
  selector: 'cc-published-menus',
  imports: [EmptyComponent, ButtonComponent, IconComponent, MenuEditorComponent, MenuCopyComponent, TableFrameComponent, TableComponent, ExportCsvComponent],
  template: `
    @if (rows().length) {
      <cc-table-frame class="mt-5" label="Published menus" i18n-label="@@menus.published">
        <cc-export-csv ccTableToolbar class="ml-auto" [table]="csv()" />
        <table ccTable [stickyFirst]="true" data-menus>
          <thead>
            <tr>
              <th scope="col" i18n="@@orders.day">Day</th>
              <th scope="col" i18n="@@menus.dishesOrderedOfCooked">Dishes, ordered of cooked</th>
              <th scope="col" i18n="@@manage.pickupWindows">Pickup windows</th>
              <th scope="col" i18n="@@menus.state">State</th>
              <th scope="col"><span class="sr-only" i18n="@@orders.actions">Actions</span></th>
            </tr>
          </thead>
          @for (row of rows(); track row.menu.id) {
            <tbody [attr.data-menu-date]="row.menu.date" [attr.data-past]="row.past ? '' : null">
              <tr>
                <td class="min-w-[8rem]"><span class="font-display text-base font-bold text-fg">{{ row.label }}</span></td>
                <td class="min-w-[14rem]">
                  <ul class="grid gap-1.5" [attr.aria-label]="labels.dishesOf(row.label)">
                    @for (dish of row.dishes; track dish.menuItemId) {
                      <li>
                        <span class="flex items-baseline justify-between gap-3">
                          <span class="flex min-w-0 items-baseline gap-2">
                            <span class="h-2.5 w-2.5 shrink-0 rounded-sm" [class]="fill(dish.category)" aria-hidden="true"></span>
                            <span class="min-w-0 break-words">{{ dish.name }}</span>
                          </span>
                          <span class="shrink-0 whitespace-nowrap" i18n="@@menus.orderedOfCooked"><span class="font-display font-semibold">{{ dish.ordered }}</span> of <span class="font-display">{{ dish.total }}</span></span>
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
                  <p class="whitespace-nowrap" i18n="@@menus.windowCount">{row.menu.slots.length, plural, =1 {<span class="font-display font-semibold">1</span> window} other {<span class="font-display font-semibold">{{ row.menu.slots.length }}</span> windows}}</p>
                  <p class="whitespace-nowrap text-fg-muted" i18n="@@menus.placesBooked"><span class="font-display font-semibold text-fg">{{ row.booked }}</span> of <span class="font-display">{{ row.places }}</span> places booked</p>
                  @if (row.menu.slots.length) {
                    <details class="group">
                      <summary class="inline-flex min-h-tap cursor-pointer items-center gap-1 font-semibold text-fg"><ng-container i18n="@@menus.eachWindow">Each window</ng-container>
                        <cc-icon name="chevron" class="transition-transform duration-quick ease-out group-open:rotate-180" />
                      </summary>
                      <ul class="grid gap-0.5 pb-1" [attr.aria-label]="labels.windowsOf(row.label)">
                        @for (slot of row.menu.slots; track slot.id) {
                          <li class="flex items-baseline justify-between gap-4">
                            <span class="font-display">{{ slot.start.slice(0, 5) }}</span>
                            <span class="whitespace-nowrap" i18n="@@menus.bookedOfPlaces"><span class="font-display font-semibold">{{ slot.booked }}</span> of <span class="font-display">{{ slot.capacity }}</span></span>
                          </li>
                        }
                      </ul>
                    </details>
                  }
                </td>
                <td class="whitespace-nowrap">
                  @if (row.past) {
                    <span class="rounded bg-closed-soft px-2 py-0.5 font-semibold text-closed" i18n="@@menus.past">Past</span>
                  } @else if (row.locked) {
                    <span class="rounded bg-closed-soft px-2 py-0.5 font-semibold text-closed" i18n="@@menus.locked">Locked</span>
                  } @else {
                    <span class="rounded bg-sunken px-2 py-0.5 font-semibold text-fg" i18n="@@menus.open">Open</span>
                  }
                </td>
                <td class="w-px">
                  <div class="flex flex-nowrap items-center justify-end gap-2">
                    @if (confirming() === row.menu.id) {
                      <span class="whitespace-nowrap font-semibold text-fg" i18n="@@action.deleteForGood">Delete for good?</span>
                      <button ccButton size="sm" variant="danger" type="button" [disabled]="busy() === row.menu.id" (click)="confirm(row.menu)" [attr.aria-label]="labels.confirmDeleteOf(row.label)" i18n="@@menus.confirmDelete">Confirm delete</button>
                      <button ccButton size="sm" variant="quiet" type="button" (click)="keep(row.menu)" data-keep i18n="@@action.keep">Keep</button>
                    } @else {
                      <button ccButton size="sm" variant="secondary" type="button" class="whitespace-nowrap" [disabled]="busy() === row.menu.id" (click)="toggleCopy(row.menu.id)"
                        [attr.aria-expanded]="copying() === row.menu.id" [attr.aria-label]="labels.copyOf(row.label)" i18n="@@menus.copyTo">Copy to…</button>
                      @if (!row.locked) {
                        <button ccButton size="sm" variant="secondary" type="button" [disabled]="busy() === row.menu.id" (click)="toggleEdit(row.menu.id)"
                          [attr.aria-expanded]="editing() === row.menu.id" [attr.aria-label]="labels.editOf(row.label)" i18n="@@action.edit">Edit</button>
                        @if (editing() !== row.menu.id && copying() !== row.menu.id) {
                          <button ccButton size="sm" variant="quiet" type="button" [disabled]="busy() === row.menu.id" (click)="askDelete(row.menu)" [attr.aria-label]="labels.deleteOf(row.label)" data-delete i18n="@@action.delete">Delete</button>
                        }
                      }
                      @if (row.past) {
                        <button ccButton size="sm" variant="quiet" type="button" (click)="closeSource()" [attr.aria-label]="labels.closeOf(row.label)" i18n="@@action.close">Close</button>
                      }
                    }
                  </div>
                </td>
              </tr>
              @if (copying() === row.menu.id) {
                <tr data-menu-copy>
                  <td colspan="5" class="cc-expanded">
                    <div class="cc-expanded-body">
                      <cc-menu-copy [menu]="row.menu" [label]="row.label" [products]="products()" [day]="day()" [taken]="taken()"
                        (copied)="copiedDone($event)" (cancelled)="copying.set('')" />
                    </div>
                  </td>
                </tr>
              }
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
      <cc-empty class="mt-5" heading="No menu is published from today on. Publish one above." i18n-heading="@@menus.noneFromToday" />
    }
  `
})
export class PublishedMenusComponent {
  protected readonly labels = LABELS;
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
  /** A past day's menu to copy (CP1), shown first; null for none. */
  readonly source = input<DailyMenu | null>(null);
  /** A copy the API published, as it returned it. */
  readonly copied = output<DailyMenu>();
  /** The past day's menu was closed. */
  readonly sourceClosed = output<void>();

  /** The menu whose delete waits for a second click. */
  readonly confirming = signal('');
  /** A row's buttons swap for the delete's second click: the focus goes to what replaced the one pressed. */
  private readonly focus = focusWhenRendered();
  /** The menu being edited: one at a time. */
  readonly editing = signal('');
  /** The menu whose copy form is open: one expanded row at a time, the editor's or this. */
  readonly copying = signal('');

  /** The dates that already have a menu: a copy's date field says so before the API refuses. */
  readonly taken = computed(() => this.menus().map(menu => menu.date));

  readonly rows = computed<PublishedMenuRow[]>(() => {
    const day = this.day();
    const source = this.source();
    const published = [...this.menus()].sort((a, b) => a.date.localeCompare(b.date)).map(menu => this.row(menu, day, false));
    return source ? [this.row(source, day, true), ...published] : published;
  });

  /** A row per published menu and dish: the menus by date, each menu's dishes as the table lists them. */
  readonly csv = computed(() => {
    const rows = this.rows().filter(row => !row.past);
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
    this.copying.set('');
    this.editing.update(open => (open === id ? '' : id));
  }

  /** *Copy to…* opens the menu's copy form, or closes it when it is open; it closes the editor first. */
  toggleCopy(id: string): void {
    this.confirming.set('');
    this.editing.set('');
    this.copying.update(open => (open === id ? '' : id));
  }

  copiedDone(menu: DailyMenu): void {
    this.copying.set('');
    this.copied.emit(menu);
  }

  closeSource(): void {
    if (this.copying() === this.source()?.id) this.copying.set('');
    this.sourceClosed.emit();
  }

  done(menu: DailyMenu): void {
    this.editing.set('');
    this.saved.emit(menu);
  }

  /** *Delete* asks for a second click, and the focus goes to *Keep*: the safe answer, never the delete itself. */
  askDelete(menu: DailyMenu): void {
    this.confirming.set(menu.id);
    this.focus(`[data-menu-date="${menu.date}"] [data-keep]`);
  }

  /** *Keep* brings the row's buttons back, with the focus on its *Delete*. */
  keep(menu: DailyMenu): void {
    this.confirming.set('');
    this.focus(`[data-menu-date="${menu.date}"] [data-delete]`);
  }

  /** The second click: the row's buttons are back but busy until the API answers, so the focus waits on the table. */
  confirm(menu: DailyMenu): void {
    this.confirming.set('');
    this.delete.emit(menu);
    this.focus('.cc-table-frame', { ifLost: true });
  }

  private row(menu: DailyMenu, day: CanteenDay | null, past: boolean): PublishedMenuRow {
    return {
      menu,
      label: dayLabel(menu.date, day?.today),
      locked: past || (!!day && isClosed(menu.date, day)),
      past,
      dishes: this.dishesOf(menu),
      booked: menu.slots.reduce((sum, slot) => sum + slot.booked, 0),
      places: menu.slots.reduce((sum, slot) => sum + slot.capacity, 0)
    };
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
      .map(entry => ({ menuItemId: entry.menuItemId, name: DEACTIVATED_DISH, category: '', ordered: entry.portionsTotal - entry.portionsLeft, total: entry.portionsTotal }));
    return [...named, ...unnamed];
  }
}
