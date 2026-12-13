import { Component, DestroyRef, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { DailyMenusApiService } from '../../core/api/daily-menus-api.service';
import { problemMessage } from '../../core/api/api-error';
import { DailyMenu, Product, UpdateDailyMenuRequest } from '../../core/models/api.models';
import { PickupWindow, windowText } from '../../core/time/canteen-time';
import { ButtonComponent } from '../../shared/ui/button.component';
import { FieldComponent, InputDirective } from '../../shared/ui/field.component';
import { servingLine } from '../menu/serving-line';

/** A dish in the editor: portions as typed, and what is ordered (the least the API accepts, R14). */
interface DishRow { menuItemId: string; name: string; portions: number; ordered: number }
/** A pickup window in the editor: places as typed, and what is booked. */
interface WindowRow { start: string; end: string; capacity: number; booked: number }

/** An entry whose dish is not among the active dishes: a deactivated dish, which stays on its menus (also Published menus' name for it). */
export const DEACTIVATED_DISH = $localize`:@@menus.deactivatedDish:A deactivated dish`;

/** Accessible names that hold a dish, a day or a time, in the app's language (D57). */
const LABELS = {
  editOf: (day: string) => $localize`:@@menus.editOf:Edit the menu of ${day}:day:`,
  portionsOf: (name: string) => $localize`:@@editor.portionsOf:Portions of ${name}:name:`,
  removeNamed: (name: string) => $localize`:@@editor.removeNamed:Remove ${name}:name:`,
  placesAt: (time: string) => $localize`:@@editor.placesAt:Places at ${time}:time:`,
  removeWindowAt: (time: string) => $localize`:@@editor.removeWindowAt:Remove the window at ${time}:time:`
};

/**
 * Edits a published menu in its expanded row under Published menus (UC-15, `PUT /api/v1/daily-menus/{id}`): each dish's portions and each window's
 * places, a dish or window removed, an active dish or a default window (D3) added. The date cannot change. Save sends
 * the full lists; dishes and windows kept keep their orders. The minimums and the disabled *Remove* are hints from the
 * menu the API returned: the API decides (R14) and its refusal shows here, in the row, with the editor still open.
 */
@Component({
  selector: 'cc-menu-editor',
  imports: [FormsModule, ButtonComponent, FieldComponent, InputDirective],
  template: `
    <form (ngSubmit)="save()" [attr.aria-label]="labels.editOf(label())">
      <h3 class="text-sm font-semibold text-fg-muted" i18n="@@editor.dishes">Dishes, portions cooked</h3>
      <ul class="mt-2 grid gap-x-8 gap-y-2 xl:grid-cols-2" aria-label="Dishes on the menu" i18n-aria-label="@@editor.dishesOnMenu">
        @for (dish of dishes(); track dish.menuItemId) {
          <li class="flex flex-wrap items-center gap-x-3 gap-y-1" data-dish-row>
            <span class="min-w-0 flex-1 basis-full break-words text-sm text-fg sm:basis-40">{{ dish.name }}
              @if (dish.ordered > 0) { <span class="block text-fg-muted" i18n="@@editor.ordered"><span class="font-display">{{ dish.ordered }}</span> ordered</span> }
            </span>
            <input ccInput class="!w-24 font-display" type="number" [min]="minimum(dish.ordered)" [name]="'portions-' + dish.menuItemId"
              [ngModel]="dish.portions" (ngModelChange)="setPortions(dish.menuItemId, $event)" [attr.aria-label]="labels.portionsOf(dish.name)">
            <button ccButton variant="quiet" type="button" [disabled]="dish.ordered > 0" (click)="removeDish(dish.menuItemId)"
              [attr.aria-label]="labels.removeNamed(dish.name)" i18n="@@action.remove">Remove</button>
          </li>
        }
      </ul>
      @if (addableDishes().length) {
        <div class="mt-3 flex flex-wrap items-end gap-2">
          <cc-field label="Add a dish" i18n-label="@@dishes.add" class="min-w-0 flex-1 basis-48">
            <select ccInput name="new-dish" [(ngModel)]="newDish">
              <option value="" i18n="@@editor.chooseDish">Choose a dish</option>
              @for (product of addableDishes(); track product.id) { <option [value]="product.id">{{ product.name }}</option> }
            </select>
          </cc-field>
          <button ccButton variant="secondary" type="button" [disabled]="!newDish()" (click)="addDish()" i18n="@@dishes.addDish">Add dish</button>
        </div>
      }

      <h3 class="mt-5 text-sm font-semibold text-fg-muted" i18n="@@editor.windows">Pickup windows, places</h3>
      <ul class="mt-2 grid gap-x-8 gap-y-2 sm:grid-cols-2 xl:grid-cols-3" aria-label="Pickup windows on the menu" i18n-aria-label="@@editor.windowsOnMenu">
        @for (window of windows(); track window.start) {
          <li class="flex flex-wrap items-center gap-x-3 gap-y-1" data-window-row>
            <span class="min-w-0 flex-1 basis-16 text-sm text-fg"><span class="font-display">{{ window.start.slice(0, 5) }}</span>
              @if (window.booked > 0) { <span class="block text-fg-muted" i18n="@@editor.booked"><span class="font-display">{{ window.booked }}</span> booked</span> }
            </span>
            <input ccInput class="!w-20 font-display" type="number" [min]="minimum(window.booked)" [name]="'capacity-' + window.start"
              [ngModel]="window.capacity" (ngModelChange)="setCapacity(window.start, $event)" [attr.aria-label]="labels.placesAt(window.start.slice(0, 5))">
            <button ccButton variant="quiet" type="button" [disabled]="window.booked > 0" (click)="removeWindow(window.start)"
              [attr.aria-label]="labels.removeWindowAt(window.start.slice(0, 5))" i18n="@@action.remove">Remove</button>
          </li>
        }
      </ul>
      @if (addableWindows().length) {
        <div class="mt-3 flex flex-wrap items-end gap-2">
          <cc-field label="Add a pickup window" i18n-label="@@editor.addWindow" class="min-w-0 flex-1 basis-48">
            <select ccInput class="font-display" name="new-window" [(ngModel)]="newWindow">
              <option value="" i18n="@@editor.chooseWindow">Choose a window</option>
              @for (window of addableWindows(); track window.start) { <option [value]="window.start">{{ windowText(window.start, window.end) }}</option> }
            </select>
          </cc-field>
          <button ccButton variant="secondary" type="button" [disabled]="!newWindow()" (click)="addWindow()" i18n="@@editor.addWindowButton">Add window</button>
        </div>
      }

      <div aria-live="polite">
        @if (error()) { <p role="alert" class="mt-4 rounded border border-danger/40 bg-danger-soft p-3 text-sm font-semibold text-danger">{{ error() }}</p> }
      </div>
      <div class="mt-5 flex flex-wrap items-center justify-end gap-2">
        <button ccButton variant="quiet" type="button" (click)="cancelled.emit()" i18n="@@action.cancel">Cancel</button>
        <button ccButton type="submit" [disabled]="!canSave()" i18n="@@ticket.save">Save changes</button>
      </div>
    </form>
  `
})
export class MenuEditorComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  protected readonly labels = LABELS;
  private readonly api = inject(DailyMenusApiService);
  protected readonly windowText = windowText;

  readonly menu = input.required<DailyMenu>();
  /** The menu's day as its row says it ("Thu 26 Nov"), for the form's name. */
  readonly label = input('');
  /** The active dishes: names, and those that can be added. */
  readonly products = input.required<Product[]>();
  /** The default pickup windows of the API's settings (D3): those not on the menu can be added. */
  readonly defaultWindows = input<PickupWindow[]>([]);
  /** A new dish's portions and a new window's places: the publish form's values. */
  readonly defaultPortions = input(20);
  readonly defaultCapacity = input(20);
  readonly saved = output<DailyMenu>();
  readonly cancelled = output<void>();

  readonly dishes = signal<DishRow[]>([]);
  readonly windows = signal<WindowRow[]>([]);
  readonly newDish = signal('');
  readonly newWindow = signal('');
  readonly saving = signal(false);
  readonly error = signal('');
  private original = '';

  readonly addableDishes = computed(() => {
    const onMenu = new Set(this.dishes().map(dish => dish.menuItemId));
    return [...this.products()].filter(product => !onMenu.has(product.id)).sort((a, b) => a.name.localeCompare(b.name));
  });
  readonly addableWindows = computed(() => {
    const offered = new Set(this.windows().map(window => window.start));
    return this.defaultWindows().filter(window => !offered.has(window.start));
  });
  /** The `PUT` body: every dish and window kept and the new ones, the windows by start. */
  readonly request = computed<UpdateDailyMenuRequest>(() => ({
    entries: this.dishes().map(dish => ({ menuItemId: dish.menuItemId, portionsTotal: Number(dish.portions) })),
    slots: [...this.windows()].sort((a, b) => a.start.localeCompare(b.start)).map(window => ({ start: window.start, end: window.end, capacity: Number(window.capacity) }))
  }));
  readonly canSave = computed(() => {
    const request = this.request();
    return !this.saving() && request.entries.length > 0 && request.slots.length > 0 && JSON.stringify(request) !== this.original;
  });

  ngOnInit(): void {
    const menu = this.menu();
    const byId = new Map(this.products().map(product => [product.id, product]));
    const known = servingLine(menu.entries.flatMap(entry => {
      const product = byId.get(entry.menuItemId);
      return product ? [{ ...product, portionsLeft: entry.portionsLeft, portionsTotal: entry.portionsTotal }] : [];
    })).flatMap(group => group.dishes).map(dish => ({ menuItemId: dish.id, name: dish.name, portions: dish.portionsTotal, ordered: dish.portionsTotal - dish.portionsLeft }));
    const unknown = menu.entries.filter(entry => !byId.has(entry.menuItemId))
      .map(entry => ({ menuItemId: entry.menuItemId, name: DEACTIVATED_DISH, portions: entry.portionsTotal, ordered: entry.portionsTotal - entry.portionsLeft }));
    this.dishes.set([...known, ...unknown]);
    this.windows.set(menu.slots.map(slot => ({ start: slot.start, end: slot.end, capacity: slot.capacity, booked: slot.booked })));
    this.original = JSON.stringify(this.request());
  }

  /** The least a field accepts: what is already ordered or booked, and at least 1. */
  minimum(taken: number): number {
    return Math.max(1, taken);
  }

  setPortions(id: string, value: number): void {
    this.dishes.update(rows => rows.map(row => (row.menuItemId === id ? { ...row, portions: value } : row)));
  }

  setCapacity(start: string, value: number): void {
    this.windows.update(rows => rows.map(row => (row.start === start ? { ...row, capacity: value } : row)));
  }

  removeDish(id: string): void {
    this.dishes.update(rows => rows.filter(row => row.menuItemId !== id));
  }

  removeWindow(start: string): void {
    this.windows.update(rows => rows.filter(row => row.start !== start));
  }

  addDish(): void {
    const product = this.products().find(item => item.id === this.newDish());
    if (!product) return;
    this.dishes.update(rows => [...rows, { menuItemId: product.id, name: product.name, portions: this.defaultPortions(), ordered: 0 }]);
    this.newDish.set('');
  }

  addWindow(): void {
    const window = this.defaultWindows().find(item => item.start === this.newWindow());
    if (!window) return;
    this.windows.update(rows => [...rows, { ...window, capacity: this.defaultCapacity(), booked: 0 }].sort((a, b) => a.start.localeCompare(b.start)));
    this.newWindow.set('');
  }

  save(): void {
    if (!this.canSave()) return;
    this.saving.set(true);
    this.error.set('');
    this.api.update(this.menu().id, this.request()).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: menu => { this.saving.set(false); this.saved.emit(menu); },
      error: (error: unknown) => { this.saving.set(false); this.error.set(problemMessage(error, $localize`:@@editor.saveFailed:The menu could not be saved. Try again.`)); }
    });
  }
}
