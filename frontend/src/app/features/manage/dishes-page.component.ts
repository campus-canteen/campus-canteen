import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MenuItemsApiService } from '../../core/api/menu-items-api.service';
import { problemCode, problemMessage } from '../../core/api/api-error';
import { Allergen, Product, UpdateMenuItemRequest } from '../../core/models/api.models';
import { CsvColumn, csvFileName, csvTable } from '../../core/export/csv';
import { ButtonComponent } from '../../shared/ui/button.component';
import { DialogComponent } from '../../shared/ui/dialog.component';
import { IconComponent } from '../../shared/icon.component';
import { ExportCsvComponent } from '../../shared/ui/export-csv.component';
import { TableComponent, TableFrameComponent } from '../../shared/ui/table.component';
import { FieldComponent, InputDirective } from '../../shared/ui/field.component';
import { focusWhenRendered } from '../../shared/ui/focus';
import { FOOD_FILL, categoryLabel, foodTone } from '../../shared/ui/food';
import { ALLERGEN_NAMES, NO_ALLERGENS, allergenWords } from '../../shared/ui/allergens';
import { RonPipe } from '../../shared/ui/ron.pipe';
import { AllergenPickerComponent } from './allergen-picker.component';
import { LikedComponent } from './liked.component';
import { NOT_RATED, RecentLike, recentLikes } from './recent-likes';

type Field = 'name' | 'category' | 'price' | 'description';

/** The field a dish error belongs to; anything else is a banner. */
export function dishFieldOf(code: string): Field | null {
  if (code === 'MenuItem.NameRequired' || code === 'MenuItem.DuplicateName') return 'name';
  if (code === 'MenuItem.InvalidPrice') return 'price';
  if (code === 'MenuItem.DescriptionTooLong') return 'description';
  return null;
}

const ACTIVE = $localize`:@@dishes.active:Active`;
const DEACTIVATED = $localize`:@@dishes.deactivated:Deactivated`;

/** The export's headers and values in the app's language; an allergen by its translated name, `;`-joined. */
const DISH_CSV: readonly CsvColumn<Product>[] = [
  { header: $localize`:@@dishes.dish:Dish`, value: dish => dish.name },
  { header: $localize`:@@dishes.category:Category`, value: dish => dish.category },
  { header: $localize`:@@dishes.priceRon:Price (RON)`, value: dish => dish.price },
  { header: $localize`:@@dishes.description:Description`, value: dish => dish.description },
  { header: $localize`:@@dishes.allergens:Allergens`, value: dish => (dish.allergens.length ? dish.allergens.map(allergen => ALLERGEN_NAMES[allergen]).join('; ') : NO_ALLERGENS) },
  { header: $localize`:@@orders.status:Status`, value: dish => (dish.isActive ? ACTIVE : DEACTIVATED) }
];

/** A dish form's values as typed. */
interface DishDraft { name: string; category: string; price: number | null }

/** Accessible names that hold a dish, a day or a time, in the app's language (D57). */
const LABELS = {
  editNamed: (name: string) => $localize`:@@dishes.editNamed:Edit ${name}:name:`,
  deleteForGoodNamed: (name: string) => $localize`:@@dishes.deleteForGoodNamed:Delete ${name}:name: for good`,
  deactivateNamed: (name: string) => $localize`:@@dishes.deactivateNamed:Deactivate ${name}:name:`,
  reactivateNamed: (name: string) => $localize`:@@dishes.reactivateNamed:Reactivate ${name}:name:`,
  deleteNamed: (name: string) => $localize`:@@dishes.deleteNamed:Delete ${name}:name:`
};

/**
 * The manager's dish list (UC-1 to UC-5): every dish, active or not, *Add a dish* in a dialog, and per dish edit,
 * deactivate or reactivate, and delete. Only an inactive dish stays off new menus; a dish already on a menu cannot be
 * deleted (R13), which the API says and the page explains. Delete asks once more on the row, since it cannot be undone.
 * The dishes are one table at every width (D51, UI4), scrolling sideways on a phone with the name in view; a dish being
 * edited becomes an expanded row holding its form. *Export CSV* saves the rows the table shows, in its order.
 * A dish has a description and the EU's 14 allergens as toggle chips (D49, R21, R22), in both forms; the table shows
 * the description's first line under the name and the allergens in words. The description takes the column's width
 * (`w-0 min-w-full`), never sets it: on a phone a wider sticky *Dish* column covered the row's *Edit* (AL2's shots).
 * *Liked (30 days)* after *Price* (Sprint 8 item 4): each dish's liked share over the last 30 days from route 30
 * (`recentLikes`), or the dash when it has no rating; a side read that never blocks the page, and not in the export.
 */
@Component({
  selector: 'cc-dishes-page',
  imports: [FormsModule, RonPipe, ButtonComponent, FieldComponent, InputDirective, TableFrameComponent, TableComponent, ExportCsvComponent,
    AllergenPickerComponent, LikedComponent, DialogComponent, IconComponent],
  template: `
    <main class="mx-auto max-w-[1400px] px-4 py-6 md:px-8 md:py-8 xl:px-12">
      <div class="flex flex-wrap items-center justify-between gap-4">
        <h1 class="font-display text-page font-bold text-fg" i18n="@@nav.dishes">Dishes</h1>
        <button ccButton type="button" (click)="adding.set(true)" aria-haspopup="dialog" data-add-dish><cc-icon name="plus" /><ng-container i18n="@@dishes.add">Add a dish</ng-container></button>
      </div>
      <p class="mt-3 max-w-[65ch] text-base text-fg-muted" i18n="@@dishes.intro">The dishes you can put on a menu. A deactivated dish stays on the menus it is already on but cannot be added to a new one.</p>

      <div aria-live="polite">
        @if (message()) { <p role="status" class="mt-8 rounded border border-ok/40 bg-ok-soft p-4 text-sm font-semibold text-ok">{{ message() }}</p> }
        @if (error()) { <p role="alert" class="mt-8 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ error() }}</p> }
      </div>

      <datalist id="dish-categories">@for (category of categories(); track category) { <option [value]="category"></option> }</datalist>

      <section aria-labelledby="list-heading" class="mt-10">
        <div class="flex flex-wrap items-end justify-between gap-4">
          <h2 id="list-heading" class="font-display text-section font-bold text-fg">
            <ng-container i18n="@@dishes.all">All dishes</ng-container>@if (dishes().length) {&ngsp;<span class="font-normal text-fg-muted" i18n="@@dishes.activeOf">({{ activeCount() }} active of {{ dishes().length }})</span> }
          </h2>
          <div class="flex w-full flex-wrap items-end gap-2 sm:w-auto">
          <cc-field label="Search dishes" i18n-label="@@dishes.search" class="min-w-0 grow sm:w-64"><input ccInput type="search" [(ngModel)]="search" placeholder="Name or category" i18n-placeholder="@@dishes.searchPlaceholder"></cc-field>
          <cc-export-csv [table]="csv()" />
          </div>
        </div>

        @if (loading() && !dishes().length) {
          <p class="mt-4 text-sm text-fg-muted" i18n="@@dishes.loading">Loading the dishes.</p>
        } @else if (!dishes().length && !error()) {
          <div class="mt-4 rounded border border-dashed border-rim-strong p-10 text-center">
            <p class="font-display text-xl font-bold text-fg" i18n="@@dishes.none">No dishes yet.</p>
            <p class="mt-1 text-sm text-fg-muted" i18n="@@dishes.noneHint">Add the first one, then put it on a menu in Menus.</p>
          </div>
        } @else if (!shown().length) {
          <p class="mt-4 text-sm text-fg-muted" i18n="@@dishes.noMatch">No dish matches “{{ search() }}”.</p>
        } @else {
          <cc-table-frame class="mt-4" label="All dishes" i18n-label="@@dishes.all">
            <table ccTable [stickyFirst]="true" data-dishes>
              <thead>
                <tr>
                  <th scope="col" i18n="@@dishes.dish">Dish</th>
                  <th scope="col" i18n="@@dishes.category">Category</th>
                  <th scope="col" i18n="@@dishes.allergens">Allergens</th>
                  <th scope="col" class="text-right" i18n="@@dishes.price">Price</th>
                  <th scope="col" class="whitespace-nowrap text-right" i18n="@@manage.liked30">Liked (30 days)</th>
                  <th scope="col" i18n="@@orders.status">Status</th>
                  <th scope="col"><span class="sr-only" i18n="@@orders.actions">Actions</span></th>
                </tr>
              </thead>
              <tbody>
                @for (dish of shown(); track dish.id) {
                  @if (editing() === dish.id) {
                    <tr data-dish-editor [attr.data-dish]="dish.id">
                      <td colspan="7" class="cc-expanded">
                        <form (ngSubmit)="save(dish)" novalidate [attr.aria-label]="labels.editNamed(dish.name)" class="cc-expanded-body grid grid-cols-1 gap-4">
                          <div class="grid grid-cols-1 items-start gap-3 sm:grid-cols-2 lg:grid-cols-[minmax(0,2fr)_minmax(0,1fr)_9rem]">
                            <cc-field label="Name" i18n-label="@@field.name" [error]="editError().name ?? ''"><input ccInput name="editName" autocomplete="off" [(ngModel)]="editName"></cc-field>
                            <cc-field label="Category" i18n-label="@@dishes.category"><input ccInput name="editCategory" autocomplete="off" list="dish-categories" [(ngModel)]="editCategory"></cc-field>
                            <cc-field label="Price (RON)" i18n-label="@@dishes.priceRon" [error]="editError().price ?? ''"><input ccInput name="editPrice" type="number" min="0.01" step="0.01" inputmode="decimal" class="font-display" [(ngModel)]="editPrice"></cc-field>
                          </div>
                          <cc-field label="Description" i18n-label="@@dishes.description" hint="Optional: what the dish is and its main ingredients, in a sentence." i18n-hint="@@dishes.descriptionHint" [error]="editError().description ?? ''">
                            <input ccInput name="editDescription" autocomplete="off" [(ngModel)]="editDescription">
                          </cc-field>
                          <cc-allergen-picker [(allergens)]="editAllergens" data-edit-allergens />
                          <div class="flex gap-2">
                            <button ccButton type="submit" [disabled]="busy() === dish.id || !editComplete()">@if (busy() === dish.id) { <ng-container i18n="@@action.saving">Saving</ng-container> } @else { <ng-container i18n="@@action.save">Save</ng-container> }</button>
                            <button ccButton variant="quiet" type="button" (click)="closeEditor(dish)" i18n="@@action.cancel">Cancel</button>
                          </div>
                        </form>
                      </td>
                    </tr>
                  } @else {
                    <tr [class.text-fg-muted]="!dish.isActive" [attr.data-dish]="dish.id">
                      <td class="min-w-[9rem]">
                        <span class="font-semibold" [class.text-fg]="dish.isActive">{{ dish.name }}</span>
                        @if (dish.description) { <span class="block w-0 min-w-full truncate text-fg-muted" [title]="dish.description" data-dish-description>{{ dish.description }}</span> }
                      </td>
                      <td class="whitespace-nowrap">
                        <span class="mr-2 inline-block h-2.5 w-2.5 rounded-sm" [class]="fill(dish.category)" aria-hidden="true"></span>{{ categoryLabel(dish.category) }}
                      </td>
                      <td class="min-w-[10rem]" [class.text-fg-muted]="!dish.allergens.length" data-dish-allergens>{{ words(dish.allergens) }}</td>
                      <td class="cc-num">{{ dish.price | ron }}</td>
                      @let liked = like(dish.id);
                      <td class="cc-num whitespace-nowrap" data-liked><cc-liked [share]="liked.likedShare" [ratings]="liked.ratings" /></td>
                      <td class="whitespace-nowrap">
                        @if (dish.isActive) { <span class="rounded bg-ok-soft px-2 py-0.5 font-semibold text-ok" i18n="@@dishes.active">Active</span> }
                        @else { <span class="rounded bg-sunken px-2 py-0.5 font-semibold text-fg-muted" i18n="@@dishes.deactivated">Deactivated</span> }
                      </td>
                      <td class="w-px">
                        @if (confirming() === dish.id) {
                          <div class="flex flex-nowrap items-center justify-end gap-2">
                            <span class="whitespace-nowrap font-semibold text-fg" i18n="@@action.deleteForGood">Delete for good?</span>
                            <button ccButton size="sm" variant="danger" type="button" [disabled]="busy() === dish.id" (click)="remove(dish)" [attr.aria-label]="labels.deleteForGoodNamed(dish.name)" i18n="@@action.delete">Delete</button>
                            <button ccButton size="sm" variant="quiet" type="button" (click)="keep(dish)" data-keep i18n="@@action.keep">Keep</button>
                          </div>
                        } @else {
                          <div class="flex flex-nowrap justify-end gap-2">
                            <button ccButton size="sm" variant="secondary" type="button" [disabled]="busy() === dish.id" (click)="edit(dish)" [attr.aria-label]="labels.editNamed(dish.name)" data-edit i18n="@@action.edit">Edit</button>
                            @if (dish.isActive) {
                              <button ccButton size="sm" variant="secondary" type="button" [disabled]="busy() === dish.id" (click)="setActive(dish, false)" [attr.aria-label]="labels.deactivateNamed(dish.name)" i18n="@@dishes.deactivate">Deactivate</button>
                            } @else {
                              <button ccButton size="sm" variant="secondary" type="button" [disabled]="busy() === dish.id" (click)="setActive(dish, true)" [attr.aria-label]="labels.reactivateNamed(dish.name)" i18n="@@dishes.reactivate">Reactivate</button>
                            }
                            <button ccButton size="sm" variant="quiet" type="button" [disabled]="busy() === dish.id" (click)="askDelete(dish)" [attr.aria-label]="labels.deleteNamed(dish.name)" data-delete i18n="@@action.delete">Delete</button>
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

      <!-- What was typed stays when the dialog is closed by mistake: only adding the dish empties it. -->
      <cc-dialog heading="Add a dish" i18n-heading="@@dishes.add" [wide]="true" [open]="adding()" (closed)="adding.set(false)">
        @if (adding()) {
          <form (ngSubmit)="create()" novalidate class="mt-4 grid grid-cols-1 gap-5" data-new-dish>
            <div class="grid grid-cols-1 items-start gap-4 sm:grid-cols-2">
              <cc-field class="sm:col-span-2" label="Name" i18n-label="@@field.name" [error]="createError().name ?? ''"><input ccInput name="name" autocomplete="off" [(ngModel)]="newName"></cc-field>
              <cc-field label="Category" i18n-label="@@dishes.category" hint="Soup, Main, Side or Dessert, or your own." i18n-hint="@@dishes.categoryHint" [error]="createError().category ?? ''">
                <input ccInput name="category" autocomplete="off" list="dish-categories" [(ngModel)]="newCategory">
              </cc-field>
              <cc-field label="Price (RON)" i18n-label="@@dishes.priceRon" [error]="createError().price ?? ''"><input ccInput name="price" type="number" min="0.01" step="0.01" inputmode="decimal" class="font-display" [(ngModel)]="newPrice"></cc-field>
            </div>
            <cc-field label="Description" i18n-label="@@dishes.description" hint="Optional: what the dish is and its main ingredients, in a sentence." i18n-hint="@@dishes.descriptionHint" [error]="createError().description ?? ''">
              <input ccInput name="description" autocomplete="off" [(ngModel)]="newDescription">
            </cc-field>
            <cc-allergen-picker [(allergens)]="newAllergens" data-new-allergens />
            @if (createRefused()) { <p role="alert" class="rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ createRefused() }}</p> }
            <div><button ccButton type="submit" [disabled]="creating() || !newComplete()">@if (creating()) { <ng-container i18n="@@dishes.adding">Adding</ng-container> } @else { <ng-container i18n="@@dishes.addDish">Add dish</ng-container> }</button></div>
          </form>
        }
      </cc-dialog>
    </main>
  `
})
export class DishesPageComponent {
  private readonly destroyRef = inject(DestroyRef);
  protected readonly labels = LABELS;
  private readonly api = inject(MenuItemsApiService);

  readonly dishes = signal<Product[]>([]);
  /** The last 30 days' ratings per dish (route 30); empty until it answers or when it fails. */
  readonly likes = recentLikes();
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
  readonly adding = signal(false);
  readonly creating = signal(false);
  /** A refusal that belongs to no field, said in the dialog, over the page's banner. */
  readonly createRefused = signal('');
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
  /** A row's buttons swap (the editor, the delete's second click): the focus goes to what replaced the one pressed. */
  private readonly focus = focusWhenRendered();

  constructor() { this.load(); }

  protected readonly categoryLabel = categoryLabel;

  fill(category: string): string {
    return FOOD_FILL[foodTone(category)];
  }

  /** A dish's last 30 days' ratings, or none (the dash). */
  like(id: string): RecentLike {
    return this.likes().get(id) ?? NOT_RATED;
  }

  words(allergens: readonly Allergen[]): string {
    return allergenWords(allergens);
  }

  load(): void {
    this.loading.set(true);
    this.api.getAll().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: response => { this.dishes.set(response.items); this.loading.set(false); },
      error: (error: unknown) => { this.loading.set(false); this.notify('', problemMessage(error, $localize`:@@dishes.loadFailed:The dishes could not be loaded. Try again.`)); }
    });
  }

  create(): void {
    if (this.creating() || !this.newComplete()) return;
    this.creating.set(true);
    this.createError.set({});
    this.createRefused.set('');
    this.notify('');
    this.api.create({
      name: this.newName().trim(), category: this.newCategory().trim(), price: Number(this.newPrice()),
      description: this.newDescription().trim(), allergens: this.newAllergens()
    }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: dish => {
        this.creating.set(false);
        this.dishes.update(list => [...list, dish]);
        this.newName.set('');
        this.newCategory.set('');
        this.newPrice.set(null);
        this.newDescription.set('');
        this.newAllergens.set([]);
        this.adding.set(false);
        const name = dish.name;
        this.notify($localize`:@@dishes.added:${name}:name: added. Put it on a menu in Menus.`);
      },
      error: (error: unknown) => {
        this.creating.set(false);
        this.fieldOrBanner(error, $localize`:@@dishes.addFailed:The dish could not be added. Try again.`, errors => this.createError.set(errors), message => this.createRefused.set(message));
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
    this.focus(`[data-dish="${dish.id}"] input`);
  }

  /** *Cancel* closes the editor; the focus goes back to the row's *Edit*. */
  closeEditor(dish: Product): void {
    this.editing.set('');
    this.focus(`[data-dish="${dish.id}"] [data-edit]`);
  }

  /** *Delete* asks for a second click, and the focus goes to *Keep*: the safe answer, never the delete itself. */
  askDelete(dish: Product): void {
    this.confirming.set(dish.id);
    this.focus(`[data-dish="${dish.id}"] [data-keep]`);
  }

  /** *Keep* brings the row's buttons back, with the focus on its *Delete*. */
  keep(dish: Product): void {
    this.confirming.set('');
    this.focus(`[data-dish="${dish.id}"] [data-delete]`);
  }

  save(dish: Product): void {
    if (!this.editComplete()) return;
    this.editError.set({});
    const request = {
      name: this.editName().trim(), category: this.editCategory().trim(), price: Number(this.editPrice()),
      description: this.editDescription().trim(), allergens: this.editAllergens()
    };
    this.change(dish, request, ({ name }) => $localize`:@@dishes.saved:${name}:name: saved.`, errors => this.editError.set(errors));
  }

  setActive(dish: Product, isActive: boolean): void {
    this.change(dish, { name: dish.name, category: dish.category, price: dish.price, isActive }, ({ name }) => isActive
      ? $localize`:@@dishes.reactivated:${name}:name: is active again and can go on a new menu.`
      : $localize`:@@dishes.deactivatedDone:${name}:name: is deactivated: it stays on its menus but cannot go on a new one.`);
  }

  remove(dish: Product): void {
    this.busy.set(dish.id);
    this.notify('');
    this.api.delete(dish.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.busy.set('');
        this.confirming.set('');
        this.dishes.update(list => list.filter(item => item.id !== dish.id));
        const name = dish.name;
        this.notify($localize`:@@dishes.deleted:${name}:name: deleted.`);
        this.focus('.cc-table-frame', { ifLost: true });
      },
      error: (error: unknown) => {
        this.busy.set('');
        this.confirming.set('');
        this.notify('', problemMessage(error, $localize`:@@dishes.deleteFailed:The dish could not be deleted. Try again.`));
        this.focus(`[data-dish="${dish.id}"] [data-delete]`, { ifLost: true });
        if (problemCode(error) === 'MenuItem.NotFound') this.load();
      }
    });
  }

  private change(dish: Product, request: UpdateMenuItemRequest, done: (updated: Product) => string,
    fieldErrors?: (errors: Partial<Record<Field, string>>) => void): void {
    this.busy.set(dish.id);
    this.notify('');
    this.api.update(dish.id, request).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: updated => {
        this.busy.set('');
        this.editing.set('');
        this.dishes.update(list => list.map(item => (item.id === updated.id ? updated : item)));
        this.notify(done(updated));
        this.focus(`[data-dish="${dish.id}"] [data-edit]`, { ifLost: true });
      },
      error: (error: unknown) => {
        this.busy.set('');
        if (fieldErrors) this.fieldOrBanner(error, $localize`:@@dishes.saveFailed:The dish could not be saved. Try again.`, fieldErrors);
        else this.notify('', problemMessage(error, $localize`:@@dishes.changeFailed:The dish could not be changed. Try again.`));
        if (problemCode(error) === 'MenuItem.NotFound') { this.editing.set(''); this.load(); }
      }
    });
  }

  /** A field's error under that field, anything else in the banner. */
  private fieldOrBanner(error: unknown, fallback: string, set: (errors: Partial<Record<Field, string>>) => void,
    banner = (text: string) => this.notify('', text)): void {
    const message = problemMessage(error, fallback);
    const field = dishFieldOf(problemCode(error));
    if (field) set({ [field]: message });
    else banner(message);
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
