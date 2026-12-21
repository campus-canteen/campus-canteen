import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DecimalPipe, NgTemplateOutlet } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { MenuItemsApiService } from '../../core/api/menu-items-api.service';
import { DailyMenusApiService } from '../../core/api/daily-menus-api.service';
import { ForecastApiService } from '../../core/api/forecast-api.service';
import { problemMessage } from '../../core/api/api-error';
import { DailyMenu, DemandForecast, Product } from '../../core/models/api.models';
import { CanteenClockStore } from '../../core/state/canteen-clock.store';
import { addDays, formatMenuDate, PickupWindow, pickupWindows } from '../../core/time/canteen-time';
import { ButtonComponent } from '../../shared/ui/button.component';
import { FieldComponent, InputDirective } from '../../shared/ui/field.component';
import { FOOD_FILL, categoryLabel, foodTone } from '../../shared/ui/food';
import { DAYS_AHEAD, servingLine } from '../menu/serving-line';
import { splitForecast } from './forecast-split';
import { PublishedMenusComponent } from './published-menus.component';
import { plural } from '../../core/state/plural';

/** The status after a publish: the day and how many dishes, a whole sentence per plural form (D57). */
function publishedText(date: string, count: number): string {
  return plural(count, {
    one: $localize`:@@menus.publishedDone.one:Daily menu for ${date}:date: published with ${count}:count: dish.`,
    few: $localize`:@@menus.publishedDone.few:Daily menu for ${date}:date: published with ${count}:count: dishes.`,
    other: $localize`:@@menus.publishedDone.other:Daily menu for ${date}:date: published with ${count}:count: dishes.`
  });
}

/**
 * Publish a daily menu (UC-6) and see the published ones (UC-15): a date from the canteen's today on (D31), the active dishes picked by category, one
 * portion count per dish and the places per pickup window, whose times come from the API's settings (D3). The forecast
 * of the day's total, split over the chosen dishes by how each has sold (D45), sits next to the portions as a
 * suggestion only (R10). Below, the menus published from today to 14 days ahead (D11), each edited in its row or deleted after a
 * second click while its day is open (R14: the API refuses a locked menu or one with orders). Dishes are added and changed in Dishes.
 */
@Component({
  selector: 'cc-menus-page',
  imports: [FormsModule, DecimalPipe, NgTemplateOutlet, RouterLink, ButtonComponent, FieldComponent, InputDirective, PublishedMenusComponent],
  template: `
    <main class="mx-auto max-w-[1400px] px-4 py-6 md:px-8 md:py-10 xl:px-12">
      <h1 class="font-display text-4xl font-bold text-fg md:text-5xl" i18n="@@nav.menus">Menus</h1>
      <p class="mt-3 max-w-[65ch] text-base text-fg-muted"><ng-container i18n="@@menus.intro">Choose a day and its dishes, set the portions and publish.</ng-container>@if (cutoff()) {&ngsp;<ng-container i18n="@@menus.introCutoff">Students can order until {{ cutoff() }} on the day.</ng-container>}</p>

      <ng-template #banner>
        @if (message()) { <p role="status" class="mt-8 rounded border border-ok/40 bg-ok-soft p-4 text-sm font-semibold text-ok">{{ message() }}</p> }
        @if (error()) { <p role="alert" class="mt-8 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ error() }}</p> }
      </ng-template>
      <div aria-live="polite">@if (bannerAt() === 'top') { <ng-container [ngTemplateOutlet]="banner" /> }</div>

      <div class="mt-8 grid grid-cols-1 items-start gap-8 xl:grid-cols-[minmax(0,1fr)_420px]">
        <section class="rounded-lg border border-rim bg-surface p-4 md:p-6" aria-labelledby="dishes-title">
          <div class="flex flex-wrap items-end justify-between gap-3">
            <h2 id="dishes-title" class="font-display text-2xl font-bold text-fg"><ng-container i18n="@@nav.dishes">Dishes</ng-container>&ngsp;<span class="font-normal text-fg-muted" i18n="@@menus.chosen">({{ selected().size }} chosen)</span></h2>
            <cc-field label="Search dishes" i18n-label="@@dishes.search" class="w-full sm:w-64"><input ccInput type="search" [(ngModel)]="search" placeholder="Name or category" i18n-placeholder="@@dishes.searchPlaceholder"></cc-field>
          </div>
          @for (group of groups(); track group.category) {
            <h3 class="mt-6 text-sm font-semibold text-fg-muted">{{ categoryLabel(group.category) }}</h3>
            <div class="mt-2 grid grid-cols-1 gap-2 sm:grid-cols-2 2xl:grid-cols-3">
              @for (product of group.dishes; track product.id) {
                <button type="button" (click)="toggle(product.id)" [attr.aria-pressed]="selected().has(product.id)"
                  [class]="selected().has(product.id) ? 'border-action bg-sunken ring-1 ring-action' : 'border-rim-strong bg-surface hover:bg-sunken'"
                  class="flex min-h-tap items-center gap-3 rounded border px-3 py-2 text-left transition-colors duration-quick ease-out">
                  <span class="h-2.5 w-2.5 shrink-0 rounded-sm" [class]="fill(product.category)" aria-hidden="true"></span>
                  <span class="min-w-0 flex-1 break-words text-sm font-semibold text-fg">{{ product.name }}</span>
                  <span class="font-display text-sm text-fg-muted">{{ product.price | number:'1.2-2' }}</span>
                </button>
              }
            </div>
          } @empty {
            @if (products().length) {
              <p class="mt-5 text-sm text-fg-muted" i18n="@@dishes.noMatch">No dish matches “{{ search() }}”.</p>
            } @else if (!loading()) {
              <div class="mt-5 rounded border border-dashed border-rim-strong p-8 text-center">
                <p class="font-display text-lg font-bold text-fg" i18n="@@menus.noActive">No active dishes yet.</p>
                <a ccButton variant="secondary" routerLink="/manage/dishes" class="mt-4 no-underline" i18n="@@menus.addInDishes">Add dishes in Dishes</a>
              </div>
            }
          }
        </section>

        <section class="rounded-lg border border-rim bg-surface p-4 shadow-lift md:p-6 xl:sticky xl:top-8" aria-labelledby="publish-title">
          <h2 id="publish-title" class="font-display text-2xl font-bold text-fg" i18n="@@menus.publish">Publish</h2>
          <cc-field label="Menu date" i18n-label="@@menus.menuDate" class="mt-5 w-52" [hint]="menuDate() ? format(menuDate()) : ''"><input ccInput [(ngModel)]="menuDate" type="date" [min]="today()"></cc-field>

          <div class="mt-5 grid grid-cols-2 gap-3">
            <cc-field label="Portions per dish" i18n-label="@@menus.portionsPerDish"><input ccInput class="font-display" [(ngModel)]="portions" type="number" min="1"></cc-field>
            <cc-field label="Places per window" i18n-label="@@menus.placesPerWindow"><input ccInput class="font-display" [(ngModel)]="capacity" type="number" min="1"></cc-field>
          </div>
          <div class="mt-4 rounded border border-rim bg-canvas p-3 text-sm text-fg" data-forecast-hint>
            <p>
              @if (forecastHint(); as hint) {
                <ng-container i18n="@@menus.forecastTotal">Forecast: about <span class="font-display font-semibold">{{ hint.total }}</span> portions in total.</ng-container>&ngsp;
                @if (hint.dishes.length === 0) { <ng-container i18n="@@menus.forecastChoose">Choose dishes to see it per dish.</ng-container> } @else { <ng-container i18n="@@menus.forecastByDish">By how each dish has sold:</ng-container> }
              } @else { <ng-container i18n="@@menus.noForecast">No forecast for this date.</ng-container> }
            </p>
            @if (forecastHint()?.dishes; as dishes) {
              @if (dishes.length > 0) {
                <ul class="mt-2 grid gap-1" aria-label="Forecast per chosen dish" i18n-aria-label="@@menus.forecastPerDish">
                  @for (dish of dishes; track dish.menuItemId) {
                    <li class="flex items-baseline justify-between gap-3">
                      <span>{{ dish.name }}@if (dish.isNew) {&ngsp;<span class="text-fg-muted" i18n="@@menus.newDish">(new: an average share)</span> }</span>
                      <span class="shrink-0 whitespace-nowrap font-display font-semibold" i18n="@@menus.about">about {{ dish.portions }}</span>
                    </li>
                  }
                </ul>
              }
            }
            <a routerLink="/manage/forecast" class="-mb-2 flex min-h-tap w-fit items-center font-semibold text-fg underline underline-offset-2" i18n="@@menus.seeForecast">See the forecast</a>
          </div>
          <p class="mt-4 text-sm text-fg-muted">@if (pickupSummary()) { {{ pickupSummary() }} } @else { <ng-container i18n="@@menus.windowsLoading">The pickup windows load with the canteen settings.</ng-container> }</p>
          <button ccButton size="lg" (click)="publish()" [disabled]="saving() || selected().size === 0 || windows().length === 0 || !menuDate()" class="mt-5 w-full" i18n="@@menus.publishMenu">Publish daily menu</button>
        </section>
      </div>

      <section class="mt-8 rounded-lg border border-rim bg-surface p-4 md:p-6" aria-labelledby="published-title">
        <h2 id="published-title" class="font-display text-2xl font-bold text-fg" i18n="@@menus.published">Published menus</h2>
        <p class="mt-2 max-w-[65ch] text-sm text-fg-muted" i18n="@@menus.publishedIntro">From today to 14 days ahead, as students see them. A menu can be changed until its day closes for orders, and deleted only while nobody has ordered from it. Any menu can be copied to a free day.</p>
        <form class="mt-4 flex flex-wrap items-end gap-2" (ngSubmit)="loadPast()">
          <cc-field label="Copy from a past day" i18n-label="@@menus.copyFromPast" class="w-52"><input ccInput type="date" name="past-date" [max]="yesterday()" [(ngModel)]="pastDate"></cc-field>
          <button ccButton variant="secondary" type="submit" [disabled]="!pastDate() || !today() || pastLoading()" i18n="@@menus.showMenu">Show menu</button>
        </form>
        <div aria-live="polite">@if (bannerAt() === 'menus') { <ng-container [ngTemplateOutlet]="banner" /> }</div>
        <cc-published-menus [menus]="menus()" [products]="products()" [day]="clock.day()" [loading]="menusLoading()" [busy]="deleting()" [defaultWindows]="windows()" [defaultPortions]="portions()" [defaultCapacity]="capacity()"
          [source]="pastMenu()" (delete)="remove($event)" (saved)="saved($event)" (copied)="copied($event)" (sourceClosed)="pastMenu.set(null)" />
      </section>
    </main>
  `
})
export class MenusPageComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly menusApi = inject(DailyMenusApiService);
  private readonly forecastApi = inject(ForecastApiService);
  protected readonly clock = inject(CanteenClockStore);
  protected readonly format = formatMenuDate;

  readonly products = signal<Product[]>([]);
  readonly loading = signal(true);
  readonly search = signal('');
  /** The dishes picked for the menu; replaced, never mutated, so the view sees every change. */
  readonly selected = signal<ReadonlySet<string>>(new Set());
  readonly today = signal('');
  readonly cutoff = signal('');
  /** The menu's pickup windows from the API's settings (D3); empty until they load, so nothing publishes without them. */
  readonly windows = signal<PickupWindow[]>([]);
  readonly menuDate = signal('');
  readonly portions = signal(20);
  readonly capacity = signal(20);
  readonly saving = signal(false);
  readonly message = signal('');
  readonly error = signal('');
  /** Where the banner shows: at the top, or above Published menus after a delete, so it is in view of the row clicked. */
  readonly bannerAt = signal<'top' | 'menus'>('top');
  readonly forecast = signal<DemandForecast | null>(null);
  /** The menus published from the canteen's today to 14 days ahead (D11). */
  readonly menus = signal<DailyMenu[]>([]);
  readonly menusLoading = signal(true);
  /** The menu whose delete is running. */
  readonly deleting = signal('');
  /** *Copy from a past day* (CP1): the day typed, and its menu once loaded, shown first in the list to copy. */
  readonly pastDate = signal('');
  readonly pastMenu = signal<DailyMenu | null>(null);
  readonly pastLoading = signal(false);
  /** The latest past day, from the API's today; empty until it loads. */
  readonly yesterday = computed(() => (this.today() ? addDays(this.today(), -1) : ''));

  readonly groups = computed(() => {
    const query = this.search().trim().toLowerCase();
    const matching = this.products().filter(product => !query || product.name.toLowerCase().includes(query) || product.category.toLowerCase().includes(query));
    return servingLine(matching.map(product => ({ ...product, portionsLeft: 0, portionsTotal: 0 })));
  });
  readonly pickupSummary = computed(() => {
    const windows = this.windows();
    if (!windows.length) return '';
    const count = windows.length;
    const firstStart = windows[0].start.slice(0, 5);
    const lastEnd = windows[count - 1].end.slice(0, 5);
    return plural(count, {
      one: $localize`:@@menus.pickupSummary.one:Students pick the one pickup window from ${firstStart}:from: to ${lastEnd}:to:.`,
      few: $localize`:@@menus.pickupSummary.few:Students pick one of ${count}:count: pickup windows from ${firstStart}:from: to ${lastEnd}:to:.`,
      other: $localize`:@@menus.pickupSummary.other:Students pick one of ${count}:count: pickup windows from ${firstStart}:from: to ${lastEnd}:to:.`
    });
  });
  /** The forecast's total for the menu date, split over the chosen dishes by the API's dish weights (D45): a guide only, never applied (R10). */
  readonly forecastHint = computed(() => {
    const result = this.forecast();
    const day = result?.days.find(item => item.date === this.menuDate());
    if (!result || !day) return null;
    const chosen = this.products().filter(product => this.selected().has(product.id));
    return { total: day.portions, dishes: splitForecast(day.portions, chosen, result.dishWeights) };
  });

  constructor() {
    this.clock.load().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: settings => {
        this.today.set(settings.today);
        this.loadMenus();
        this.cutoff.set(settings.orderCutoffLocal.slice(0, 5));
        if (!this.menuDate()) this.menuDate.set(settings.today);
        this.windows.set(pickupWindows(settings));
        this.capacity.set(settings.maxOrdersPerWindow);
      },
      error: (error: unknown) => { this.menusLoading.set(false); this.notify('', problemMessage(error, $localize`:@@menus.settingsFailed:The canteen settings could not be loaded.`)); }
    });
    inject(MenuItemsApiService).getProducts().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: response => { this.products.set(response.items); this.loading.set(false); },
      error: (error: unknown) => { this.loading.set(false); this.notify('', problemMessage(error, $localize`:@@menus.dishesFailed:The dishes could not be loaded.`)); }
    });
    this.loadForecast();
  }

  protected readonly categoryLabel = categoryLabel;

  fill(category: string): string {
    return FOOD_FILL[foodTone(category)];
  }

  toggle(id: string): void {
    this.selected.update(ids => {
      const next = new Set(ids);
      if (!next.delete(id)) next.add(id);
      return next;
    });
  }

  publish(): void {
    this.saving.set(true);
    const date = this.menuDate();
    const entries = this.products().filter(product => this.selected().has(product.id)).map(product => ({ menuItemId: product.id, portionsTotal: Number(this.portions()) }));
    const slots = this.windows().map(window => ({ ...window, capacity: Number(this.capacity()) }));
    this.menusApi.publish({ date, entries, slots }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => { this.notify(publishedText(formatMenuDate(date), entries.length)); this.saving.set(false); this.loadMenus(); },
      error: (error: unknown) => { this.notify('', problemMessage(error, $localize`:@@menus.publishFailed:The menu could not be published.`)); this.saving.set(false); }
    });
  }

  /** Deletes a menu (the row asked twice); the list and the forecast hint are read again either way, so they match the API. */
  remove(menu: DailyMenu): void {
    this.deleting.set(menu.id);
    this.notify('', '', 'menus');
    this.menusApi.delete(menu.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.deleting.set('');
        const date = formatMenuDate(menu.date);
        this.notify($localize`:@@menus.deleted:The menu of ${date}:date: is deleted.`, '', 'menus');
        this.loadMenus();
        this.loadForecast();
      },
      error: (error: unknown) => {
        this.deleting.set('');
        this.notify('', problemMessage(error, $localize`:@@menus.deleteFailed:The menu could not be deleted. Try again.`), 'menus');
        this.loadMenus();
      }
    });
  }

  /** A menu the editor saved: the status says so above the list, and the list is read again. */
  saved(menu: DailyMenu): void {
    const date = formatMenuDate(menu.date);
    this.notify($localize`:@@menus.saved:The menu of ${date}:date: is saved.`, '', 'menus');
    this.menus.update(list => list.map(item => (item.id === menu.id ? menu : item)));
    this.loadMenus();
  }

  /** A copy the API published (CP1): the status says so above the list, and the list and the forecast hint are read again. */
  copied(menu: DailyMenu): void {
    const date = formatMenuDate(menu.date);
    this.notify($localize`:@@menus.copied:The menu is copied to ${date}:date:.`, '', 'menus');
    this.loadMenus();
    this.loadForecast();
  }

  /** Loads a past day's menu to copy; a day without one is the API's `DailyMenu.NotFound`, said above the list. */
  loadPast(): void {
    const date = this.pastDate();
    const today = this.today();
    // Until the API's today is known, no day can be called past or not (D31): `date >= ''` would turn every day away.
    if (!date || !today) return;
    if (date >= today) {
      this.notify('', $localize`:@@menus.pastNotPast:Menus from today on are in the list below: copy them from there.`, 'menus');
      return;
    }
    this.pastLoading.set(true);
    this.notify('', '', 'menus');
    this.menusApi.getByDate(date).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: menu => { this.pastLoading.set(false); this.pastMenu.set(menu); },
      error: (error: unknown) => {
        this.pastLoading.set(false);
        this.pastMenu.set(null);
        this.notify('', problemMessage(error, $localize`:@@menus.pastFailed:That day’s menu could not be loaded. Try again.`), 'menus');
      }
    });
  }

  private loadMenus(): void {
    const today = this.today();
    this.menusApi.getRange(today, addDays(today, DAYS_AHEAD)).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: response => { this.menus.set(response.items); this.menusLoading.set(false); },
      error: (error: unknown) => { this.menusLoading.set(false); this.notify('', problemMessage(error, $localize`:@@menus.publishedFailed:The published menus could not be loaded.`)); }
    });
  }

  /** Without a forecast the page still publishes: the hint says there is none. */
  private loadForecast(): void {
    this.forecastApi.getForecast().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ next: forecast => this.forecast.set(forecast), error: () => this.forecast.set(null) });
  }

  /** One banner at a time: a success clears the last error, and an error clears the last success. */
  private notify(message: string, error = '', at: 'top' | 'menus' = 'top'): void {
    this.message.set(message);
    this.error.set(error);
    this.bannerAt.set(at);
  }
}
