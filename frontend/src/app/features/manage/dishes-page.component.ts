import { Component, computed, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MenuItemsApiService } from '../../core/api/menu-items-api.service';
import { problemCode, problemMessage } from '../../core/api/api-error';
import { Allergen, Product, UpdateMenuItemRequest } from '../../core/models/api.models';
import { CsvColumn, csvFileName, csvTable } from '../../core/export/csv';
import { ButtonComponent } from '../../shared/ui/button.component';
import { ExportCsvComponent } from '../../shared/ui/export-csv.component';
import { TableComponent, TableFrameComponent } from '../../shared/ui/table.component';
import { FieldComponent, InputDirective } from '../../shared/ui/field.component';
import { FOOD_FILL, foodTone } from '../../shared/ui/food';
import { NO_ALLERGENS, allergenWords } from '../../shared/ui/allergens';
import { AllergenPickerComponent } from './allergen-picker.component';

type Field = 'name' | 'category' | 'price' | 'description';

/** The field a dish error belongs to; anything else is a banner. */
export function dishFieldOf(code: string): Field | null {
  if (code === 'MenuItem.NameRequired' || code === 'MenuItem.DuplicateName') return 'name';
  if (code === 'MenuItem.InvalidPrice') return 'price';
  if (code === 'MenuItem.DescriptionTooLong') return 'description';
  return null;
}

const DISH_CSV: readonly CsvColumn<Product>[] = [
  { header: 'Dish', value: dish => dish.name },
  { header: 'Category', value: dish => dish.category },
  { header: 'Price (RON)', value: dish => dish.price },
  { header: 'Description', value: dish => dish.description },
  { header: 'Allergens', value: dish => (dish.allergens.length ? dish.allergens.join('; ') : NO_ALLERGENS) },
  { header: 'Status', value: dish => (dish.isActive ? 'Active' : 'Deactivated') }
];

/** A dish form's values as typed. */
interface DishDraft { name: string; category: string; price: number | null }

/**
 * The manager's dish list (UC-1 to UC-5): every dish, active or not, with a form to add one, and per dish edit,
 * deactivate or reactivate, and delete. Only an inactive dish stays off new menus; a dish already on a menu cannot be
 * deleted (R13), which the API says and the page explains. Delete asks once more on the row, since it cannot be undone.
 * The dishes are one table at every width (D51, UI4), scrolling sideways on a phone with the name in view; a dish being
 * edited becomes an expanded row holding its form. *Export CSV* saves the rows the table shows, in its order.
 * A dish has a description and the EU's 14 allergens as toggle chips (D49, R21, R22), in both forms; the table shows
 * the description's first line under the name and the allergens in words. The description takes the column's width
 * (`w-0 min-w-full`), never sets it: on a phone a wider sticky *Dish* column covered the row's *Edit* (AL2's shots).
 */
@Component({
  selector: 'cc-dishes-page',
  imports: [FormsModule, DecimalPipe, ButtonComponent, FieldComponent, InputDirective, TableFrameComponent, TableComponent, ExportCsvComponent,
    AllergenPickerComponent],
  template: `
    <main class="mx-auto max-w-[1200px] px-4 py-6 md:px-8 md:py-10 xl:px-12">
      <h1 class="font-display text-4xl font-bold text-fg md:text-5xl">Dishes</h1>
      <p class="mt-3 max-w-[65ch] text-base text-fg-muted">The dishes you can put on a menu. A deactivated dish stays on the menus it is already on but cannot be added to a new one.</p>

      <div aria-live="polite">
        @if (message()) { <p role="status" class="mt-8 rounded border border-ok/40 bg-ok-soft p-4 text-sm font-semibold text-ok">{{ message() }}</p> }
        @if (error()) { <p role="alert" class="mt-8 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ error() }}</p> }
      </div>

      <section aria-labelledby="add-heading" class="mt-8 rounded-lg border border-rim bg-surface p-4 md:p-6">
        <h2 id="add-heading" class="font-display text-2xl font-bold text-fg">Add a dish</h2>
        <form (ngSubmit)="create()" novalidate class="mt-5 grid grid-cols-1 gap-5">
          <div class="grid grid-cols-1 items-start gap-4 sm:grid-cols-2 lg:grid-cols-[minmax(0,2fr)_minmax(0,1fr)_9rem]">
            <cc-field label="Name" [error]="createError().name ?? ''"><input ccInput name="name" autocomplete="off" [(ngModel)]="newName"></cc-field>
            <cc-field label="Category" hint="Soup, Main, Side or Dessert, or your own." [error]="createError().category ?? ''">
              <input ccInput name="category" autocomplete="off" list="dish-categories" [(ngModel)]="newCategory">
            </cc-field>
            <cc-field label="Price (RON)" [error]="createError().price ?? ''"><input ccInput name="price" type="number" min="0.01" step="0.01" inputmode="decimal" class="font-display" [(ngModel)]="newPrice"></cc-field>
          </div>
          <cc-field label="Description" hint="Optional: what the dish is and its main ingredients, in a sentence." [error]="createError().description ?? ''">
            <input ccInput name="description" autocomplete="off" [(ngModel)]="newDescription">
          </cc-field>
          <cc-allergen-picker [(allergens)]="newAllergens" data-new-allergens />
          <div><button ccButton type="submit" [disabled]="creating() || !newComplete()">{{ creating() ? 'Adding' : 'Add dish' }}</button></div>
        </form>
        <datalist id="dish-categories">@for (category of categories(); track category) { <option [value]="category"></option> }</datalist>
      </section>

      <section aria-labelledby="list-heading" class="mt-10">
        <div class="flex flex-wrap items-end justify-between gap-4">
          <h2 id="list-heading" class="font-display text-2xl font-bold text-fg">
            All dishes @if (dishes().length) { <span class="font-normal text-fg-muted">({{ activeCount() }} active of {{ dishes().length }})</span> }
          </h2>
          <cc-field label="Search dishes" class="w-full sm:w-64"><input ccInput type="search" [(ngModel)]="search" placeholder="Name or category"></cc-field>
        </div>

        @if (loading() && !dishes().length) {
          <p class="mt-4 text-sm text-fg-muted">Loading the dishes.</p>
        } @else if (!dishes().length && !error()) {
          <div class="mt-4 rounded border border-dashed border-rim-strong p-10 text-center">
            <p class="font-display text-xl font-bold text-fg">No dishes yet.</p>
            <p class="mt-1 text-sm text-fg-muted">Add the first one above; then put it on a menu in Menus.</p>
          </div>
        } @else if (!shown().length) {
          <p class="mt-4 text-sm text-fg-muted">No dish matches “{{ search() }}”.</p>
        } @else {
          <cc-table-frame class="mt-4" label="All dishes">
            <cc-export-csv ccTableToolbar class="ml-auto" [table]="csv()" />
            <table ccTable [stickyFirst]="true" data-dishes>
              <thead>
                <tr>
                  <th scope="col">Dish</th>
                  <th scope="col">Category</th>
                  <th scope="col">Allergens</th>
                  <th scope="col" class="text-right">Price</th>
                  <th scope="col">Status</th>
                  <th scope="col"><span class="sr-only">Actions</span></th>
                </tr>
              </thead>
              <tbody>
                @for (dish of shown(); track dish.id) {
                  @if (editing() === dish.id) {
                    <tr data-dish-editor>
                      <td colspan="6" class="cc-expanded">
                        <form (ngSubmit)="save(dish)" novalidate [attr.aria-label]="'Edit ' + dish.name" class="cc-expanded-body grid grid-cols-1 gap-4">
                          <div class="grid grid-cols-1 items-start gap-3 sm:grid-cols-2 lg:grid-cols-[minmax(0,2fr)_minmax(0,1fr)_9rem]">
                            <cc-field label="Name" [error]="editError().name ?? ''"><input ccInput name="editName" autocomplete="off" [(ngModel)]="editName"></cc-field>
                            <cc-field label="Category"><input ccInput name="editCategory" autocomplete="off" list="dish-categories" [(ngModel)]="editCategory"></cc-field>
                            <cc-field label="Price (RON)" [error]="editError().price ?? ''"><input ccInput name="editPrice" type="number" min="0.01" step="0.01" inputmode="decimal" class="font-display" [(ngModel)]="editPrice"></cc-field>
                          </div>
                          <cc-field label="Description" hint="Optional: what the dish is and its main ingredients, in a sentence." [error]="editError().description ?? ''">
                            <input ccInput name="editDescription" autocomplete="off" [(ngModel)]="editDescription">
                          </cc-field>
                          <cc-allergen-picker [(allergens)]="editAllergens" data-edit-allergens />
                          <div class="flex gap-2">
                            <button ccButton type="submit" [disabled]="busy() === dish.id || !editComplete()">{{ busy() === dish.id ? 'Saving' : 'Save' }}</button>
                            <button ccButton variant="quiet" type="button" (click)="editing.set('')">Cancel</button>
                          </div>
                        </form>
                      </td>
                    </tr>
                  } @else {
                    <tr [class.text-fg-muted]="!dish.isActive">
                      <td class="min-w-[9rem]">
                        <span class="font-semibold" [class.text-fg]="dish.isActive">{{ dish.name }}</span>
                        @if (dish.description) { <span class="block w-0 min-w-full truncate text-fg-muted" [title]="dish.description" data-dish-description>{{ dish.description }}</span> }
                      </td>
                      <td class="whitespace-nowrap">
                        <span class="mr-2 inline-block h-2.5 w-2.5 rounded-sm" [class]="fill(dish.category)" aria-hidden="true"></span>{{ dish.category }}
                      </td>
                      <td class="min-w-[10rem]" [class.text-fg-muted]="!dish.allergens.length" data-dish-allergens>{{ words(dish.allergens) }}</td>
                      <td class="cc-num">{{ dish.price | number:'1.2-2' }} RON</td>
                      <td class="whitespace-nowrap">
                        @if (dish.isActive) { <span class="rounded bg-ok-soft px-2 py-0.5 font-semibold text-ok">Active</span> }
                        @else { <span class="rounded bg-sunken px-2 py-0.5 font-semibold text-fg-muted">Deactivated</span> }
                      </td>
                      <td class="w-px">
                        @if (confirming() === dish.id) {
                          <div class="flex flex-nowrap items-center justify-end gap-2">
                            <span class="whitespace-nowrap font-semibold text-fg">Delete for good?</span>
                            <button ccButton variant="danger" type="button" [disabled]="busy() === dish.id" (click)="remove(dish)" [attr.aria-label]="'Delete ' + dish.name + ' for good'">Delete</button>
                            <button ccButton variant="quiet" type="button" (click)="confirming.set('')">Keep</button>
                          </div>
                        } @else {
                          <div class="flex flex-nowrap justify-end gap-2">
                            <button ccButton variant="secondary" type="button" [disabled]="busy() === dish.id" (click)="edit(dish)" [attr.aria-label]="'Edit ' + dish.name">Edit</button>
                            @if (dish.isActive) {
                              <button ccButton variant="secondary" type="button" [disabled]="busy() === dish.id" (click)="setActive(dish, false)" [attr.aria-label]="'Deactivate ' + dish.name">Deactivate</button>
                            } @else {
                              <button ccButton variant="secondary" type="button" [disabled]="busy() === dish.id" (click)="setActive(dish, true)" [attr.aria-label]="'Reactivate ' + dish.name">Reactivate</button>
                            }
                            <button ccButton variant="quiet" type="button" [disabled]="busy() === dish.id" (click)="confirming.set(dish.id)" [attr.aria-label]="'Delete ' + dish.name">Delete</button>
                          </div>
                        }
                      </td>
                    </tr>
                  }
                }
              </tbody>
            </table>
          </cc-table-frame>
        }
      </section>
    </main>
  `
})
export class DishesPageComponent {
  private readonly api = inject(MenuItemsApiService);

  readonly dishes = signal<Product[]>([]);
  readonly loading = signal(false);
  readonly message = signal('');
  readonly error = signal('');
  readonly search = signal('');
  /** Active first, then by name; filtered by the search on name or category. */
  readonly shown = computed(() => {
    const query = this.search().trim().toLowerCase();
    return this.dishes()
      .filter(dish => !query || dish.name.toLowerCase().includes(query) || dish.category.toLowerCase().includes(query))
      .sort((a, b) => Number(b.isActive) - Number(a.isActive) || a.name.localeCompare(b.name));
  });
  readonly activeCount = computed(() => this.dishes().filter(dish => dish.isActive).length);
  /** What the table shows, in its order (a list, not a day's: the file has no date). */
  readonly csv = computed(() => csvTable(csvFileName('dishes'), DISH_CSV, this.shown()));
  /** The categories in use, offered while typing one. */
  readonly categories = computed(() => [...new Set(this.dishes().map(dish => dish.category))].sort((a, b) => a.localeCompare(b)));

  readonly newName = signal('');
  readonly newCategory = signal('');
  readonly newPrice = signal<number | null>(null);
  readonly newDescription = signal('');
  readonly newAllergens = signal<Allergen[]>([]);
  readonly creating = signal(false);
  readonly createError = signal<Partial<Record<Field, string>>>({});
  readonly newComplete = computed(() => complete({ name: this.newName(), category: this.newCategory(), price: this.newPrice() }));

  /** The dish being edited, its draft, and the dish whose change or delete is running. */
  readonly editing = signal('');
  readonly editName = signal('');
  readonly editCategory = signal('');
  readonly editPrice = signal<number | null>(null);
  readonly editDescription = signal('');
  readonly editAllergens = signal<Allergen[]>([]);
  readonly editError = signal<Partial<Record<Field, string>>>({});
  readonly editComplete = computed(() => complete({ name: this.editName(), category: this.editCategory(), price: this.editPrice() }));
  readonly busy = signal('');
  /** The dish whose delete waits for a second click. */
  readonly confirming = signal('');

  constructor() { this.load(); }

  fill(category: string): string {
    return FOOD_FILL[foodTone(category)];
  }

  words(allergens: readonly Allergen[]): string {
    return allergenWords(allergens);
  }

  load(): void {
    this.loading.set(true);
    this.api.getAll().subscribe({
      next: response => { this.dishes.set(response.items); this.loading.set(false); },
      error: (error: unknown) => { this.loading.set(false); this.notify('', problemMessage(error, 'The dishes could not be loaded. Try again.')); }
    });
  }

  create(): void {
    if (this.creating() || !this.newComplete()) return;
    this.creating.set(true);
    this.createError.set({});
    this.notify('');
    this.api.create({
      name: this.newName().trim(), category: this.newCategory().trim(), price: Number(this.newPrice()),
      description: this.newDescription().trim(), allergens: this.newAllergens()
    }).subscribe({
      next: dish => {
        this.creating.set(false);
        this.dishes.update(list => [...list, dish]);
        this.newName.set('');
        this.newCategory.set('');
        this.newPrice.set(null);
        this.newDescription.set('');
        this.newAllergens.set([]);
        this.notify(`${dish.name} added. Put it on a menu in Menus.`);
      },
      error: (error: unknown) => {
        this.creating.set(false);
        this.fieldOrBanner(error, 'The dish could not be added. Try again.', errors => this.createError.set(errors));
      }
    });
  }

  edit(dish: Product): void {
    this.confirming.set('');
    this.editError.set({});
    this.editName.set(dish.name);
    this.editCategory.set(dish.category);
    this.editPrice.set(dish.price);
    this.editDescription.set(dish.description);
    this.editAllergens.set(dish.allergens);
    this.editing.set(dish.id);
  }

  save(dish: Product): void {
    if (!this.editComplete()) return;
    this.editError.set({});
    const request = {
      name: this.editName().trim(), category: this.editCategory().trim(), price: Number(this.editPrice()),
      description: this.editDescription().trim(), allergens: this.editAllergens()
    };
    this.change(dish, request, updated => `${updated.name} saved.`, errors => this.editError.set(errors));
  }

  setActive(dish: Product, isActive: boolean): void {
    this.change(dish, { name: dish.name, category: dish.category, price: dish.price, isActive }, updated => isActive
      ? `${updated.name} is active again and can go on a new menu.`
      : `${updated.name} is deactivated: it stays on its menus but cannot go on a new one.`);
  }

  remove(dish: Product): void {
    this.busy.set(dish.id);
    this.notify('');
    this.api.delete(dish.id).subscribe({
      next: () => {
        this.busy.set('');
        this.confirming.set('');
        this.dishes.update(list => list.filter(item => item.id !== dish.id));
        this.notify(`${dish.name} deleted.`);
      },
      error: (error: unknown) => {
        this.busy.set('');
        this.confirming.set('');
        this.notify('', problemMessage(error, 'The dish could not be deleted. Try again.'));
        if (problemCode(error) === 'MenuItem.NotFound') this.load();
      }
    });
  }

  private change(dish: Product, request: UpdateMenuItemRequest, done: (updated: Product) => string,
    fieldErrors?: (errors: Partial<Record<Field, string>>) => void): void {
    this.busy.set(dish.id);
    this.notify('');
    this.api.update(dish.id, request).subscribe({
      next: updated => {
        this.busy.set('');
        this.editing.set('');
        this.dishes.update(list => list.map(item => (item.id === updated.id ? updated : item)));
        this.notify(done(updated));
      },
      error: (error: unknown) => {
        this.busy.set('');
        if (fieldErrors) this.fieldOrBanner(error, 'The dish could not be saved. Try again.', fieldErrors);
        else this.notify('', problemMessage(error, 'The dish could not be changed. Try again.'));
        if (problemCode(error) === 'MenuItem.NotFound') { this.editing.set(''); this.load(); }
      }
    });
  }

  /** A field's error under that field, anything else in the banner. */
  private fieldOrBanner(error: unknown, fallback: string, set: (errors: Partial<Record<Field, string>>) => void): void {
    const message = problemMessage(error, fallback);
    const field = dishFieldOf(problemCode(error));
    if (field) set({ [field]: message });
    else this.notify('', message);
  }

  /** One banner at a time: a success clears the last error and an error the last success. */
  private notify(message: string, error = ''): void {
    this.message.set(message);
    this.error.set(error);
  }
}

function complete(draft: DishDraft): boolean {
  return draft.name.trim() !== '' && draft.category.trim() !== '' && Number(draft.price ?? 0) > 0;
}
