import { Component, computed, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { catchError, of } from 'rxjs';
import { MenuItemsApiService } from '../../core/api/menu-items-api.service';
import { DailyMenusApiService } from '../../core/api/daily-menus-api.service';
import { ReportsApiService } from '../../core/api/reports-api.service';
import { DailyReport, DemandForecast, Product } from '../../core/models/api.models';
import { ForecastApiService } from '../../core/api/forecast-api.service';
import { DemandForecastComponent } from './demand-forecast.component';
import { problemMessage } from '../../core/api/api-error';
import { CanteenApiService } from '../../core/api/canteen-api.service';
import { formatMenuDate, PickupWindow, pickupWindows } from '../../core/time/canteen-time';
import { ButtonComponent } from '../../shared/ui/button.component';
import { FieldComponent, InputDirective } from '../../shared/ui/field.component';
import { FOOD_FILL, foodTone } from '../../shared/ui/food';

/**
 * The publisher's day planner (README §8.5): pick dishes and create new ones, publish a menu for a date with the
 * portions and pickup windows (the forecast of the day's total next to the portions, as a suggestion only, R10), and
 * read the report of any day, which has its own date so reading a past day never touches the menu being built.
 */
@Component({
  selector: 'cc-publisher-page',
  imports: [FormsModule, DecimalPipe, DemandForecastComponent, ButtonComponent, FieldComponent, InputDirective],
  template: `
    <main class="mx-auto max-w-[1500px] px-4 py-6 md:px-8 md:py-10 xl:px-12">
      <h1 class="font-display text-3xl font-bold text-fg md:text-5xl">Plan a day</h1>
      <p class="mt-3 max-w-prose text-base text-fg-muted">Choose the dishes, set the portions and publish the menu. @if (cutoff()) {Students can order until {{ cutoff() }} on the day.}</p>
      @if (message()) { <div class="mt-6 rounded border border-ok/40 bg-ok-soft p-4 text-sm font-semibold text-ok">{{ message() }}</div> }
      @if (error()) { <div class="mt-6 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ error() }}</div> }

      <div class="mt-8 grid grid-cols-1 items-start gap-8 xl:grid-cols-[minmax(0,1fr)_460px]">
        <section class="rounded-lg border border-rim bg-surface p-4 md:p-6" aria-labelledby="dishes-title">
          <div class="flex flex-wrap items-center justify-between gap-3">
            <h2 id="dishes-title" class="font-display text-2xl font-bold text-fg">Dishes</h2>
            <span class="rounded bg-action px-3 py-0.5 font-display text-sm font-bold text-on-action">{{ selected().size }} selected</span>
            <cc-field label="Search dishes" class="w-full sm:ml-auto sm:w-64"><input ccInput type="search" [(ngModel)]="searchText" placeholder="Name"></cc-field>
          </div>
          <div class="mt-5 grid grid-cols-1 gap-3 sm:grid-cols-2 2xl:grid-cols-3">
            @for (product of filteredProducts(); track product.id) {
              <button (click)="toggle(product.id)" [attr.aria-pressed]="selected().has(product.id)"
                [class]="selected().has(product.id) ? 'border-action bg-sunken ring-1 ring-action' : 'border-rim-strong bg-surface hover:bg-sunken'"
                class="flex min-h-tap items-center gap-3 rounded border p-2 text-left transition-colors duration-quick ease-out">
                <span class="h-10 w-1.5 shrink-0 rounded-sm" [class]="fill(product.category)" aria-hidden="true"></span>
                <span class="min-w-0">
                  <span class="block truncate text-sm font-semibold text-fg">{{ product.name }}</span>
                  <span class="block text-sm text-fg-muted">{{ product.category }}, {{ product.price | number:'1.2-2' }} RON</span>
                </span>
              </button>
            } @empty { <div class="col-span-full rounded border border-dashed border-rim-strong p-10 text-center text-sm text-fg-muted">No active dishes yet. Create the first one below.</div> }
          </div>

          <div class="mt-7 border-t border-dashed border-rim-strong pt-6">
            <h3 class="font-display text-lg font-bold text-fg">Create dish</h3>
            <div class="mt-3 grid grid-cols-1 items-end gap-3 sm:grid-cols-2 lg:grid-cols-[minmax(0,1fr)_minmax(0,1fr)_140px_auto]">
              <cc-field label="Dish name"><input ccInput [(ngModel)]="newName" placeholder="e.g. Chicken schnitzel"></cc-field>
              <cc-field label="Category"><input ccInput [(ngModel)]="newCategory" placeholder="Main, Soup, Dessert..."></cc-field>
              <cc-field label="Price (RON)"><input ccInput [(ngModel)]="newPrice" type="number" min="0.01" step="0.01" placeholder="0.00"></cc-field>
              <button ccButton (click)="createDish()" [disabled]="saving()">{{ saving() ? 'Creating...' : 'Create dish' }}</button>
            </div>
          </div>
        </section>

        <section class="rounded-lg border border-rim bg-surface p-4 shadow-lift md:p-6 xl:sticky xl:top-8" aria-labelledby="publish-title">
          <h2 id="publish-title" class="font-display text-2xl font-bold text-fg">Publish a menu</h2>
          <div class="mt-5 flex items-end gap-3">
            <cc-field label="Menu date" class="w-48"><input ccInput [(ngModel)]="menuDate" type="date" [min]="today()"></cc-field>
            <span class="pb-2 font-display text-xl font-bold text-fg">{{ menuDate() ? format(menuDate()) : '' }}</span>
          </div>

          <div class="mt-6 rounded border border-rim bg-canvas p-4">
            <cc-demand-forecast [forecast]="forecast()" [error]="forecastError()" [selectedDate]="menuDate()"></cc-demand-forecast>
            @if (forecastHint(); as hint) { <p class="mt-3 border-t border-dashed border-rim-strong pt-3 text-sm text-fg">{{ hint }}</p> }
          </div>

          <div class="mt-6 grid grid-cols-2 gap-3">
            <cc-field label="Portions per dish"><input ccInput [(ngModel)]="portions" type="number" min="1"></cc-field>
            <cc-field label="Places per pickup window"><input ccInput [(ngModel)]="capacity" type="number" min="1"></cc-field>
          </div>
          <p class="mt-3 text-sm text-fg-muted">{{ pickupSummary() || 'The pickup windows load with the canteen settings.' }}</p>
          <button ccButton size="lg" (click)="publish()" [disabled]="saving() || selected().size === 0 || windows().length === 0" class="mt-5 w-full">Publish daily menu</button>
        </section>
      </div>

      <section class="mt-8 rounded-lg border border-rim bg-surface p-4 md:p-6" aria-labelledby="report-title">
        <div class="flex flex-wrap items-end justify-between gap-6">
          <div>
            <h2 id="report-title" class="font-display text-2xl font-bold text-fg">Day report</h2>
            <p class="mt-1 text-sm text-fg-muted">Portions ordered, collected and not collected on any day with a menu.</p>
          </div>
          <div class="flex flex-wrap items-end gap-3">
            <cc-field label="Report date"><input ccInput [(ngModel)]="reportDate" (ngModelChange)="report.set(null)" type="date"></cc-field>
            @if (report()) { <button ccButton variant="secondary" (click)="reportVisible.set(!reportVisible())">{{ reportVisible() ? 'Hide report' : 'Show report' }}</button> }
            <button ccButton (click)="loadReport()" [disabled]="reportLoading() || !reportDate()">{{ reportLoading() ? 'Loading...' : 'Generate report' }}</button>
          </div>
        </div>
        @if (reportError()) { <p class="mt-5 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ reportError() }}</p> }
        @if (reportVisible() && report(); as dailyReport) {
          <p class="mt-6 font-display text-xl font-bold text-fg">{{ format(dailyReport.date) }}</p>
          <dl class="mt-3 grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-5">
            <div class="rounded border border-rim bg-canvas p-4"><dt class="text-sm text-fg-muted">Total portions</dt><dd class="mt-1 font-display text-3xl font-bold text-fg">{{ dailyReport.portionsTotal }}</dd></div>
            <div class="rounded border border-rim bg-canvas p-4"><dt class="text-sm text-fg-muted">Ordered</dt><dd class="mt-1 font-display text-3xl font-bold text-fg">{{ dailyReport.portionsOrdered }}</dd></div>
            <div class="rounded border border-rim bg-canvas p-4"><dt class="text-sm text-fg-muted">To collect</dt><dd class="mt-1 font-display text-3xl font-bold text-fg">{{ dailyReport.toCollect }}</dd></div>
            <div class="rounded border border-ok/40 bg-ok-soft p-4"><dt class="text-sm text-fg-muted">Picked up</dt><dd class="mt-1 font-display text-3xl font-bold text-fg">{{ dailyReport.pickedUp }}</dd></div>
            <div class="rounded border border-danger/40 bg-danger-soft p-4"><dt class="text-sm text-fg-muted">No-show</dt><dd class="mt-1 font-display text-3xl font-bold text-fg">{{ dailyReport.noShow }}</dd></div>
          </dl>
          <div class="mt-5 overflow-x-auto rounded border border-rim">
            <table class="w-full text-left text-sm"><thead class="bg-canvas text-sm font-semibold text-fg-muted"><tr><th class="px-4 py-3">Dish</th><th class="px-4 py-3">Total</th><th class="px-4 py-3">Left</th><th class="px-4 py-3">Ordered</th><th class="px-4 py-3">To collect</th><th class="px-4 py-3">Picked up</th><th class="px-4 py-3">No-show</th></tr></thead><tbody class="divide-y divide-rim font-display">@for (dish of dailyReport.dishes; track dish.menuItemId) {<tr><td class="px-4 py-3 font-sans font-semibold text-fg">{{ dish.name || 'Unnamed dish' }}</td><td class="px-4 py-3">{{ dish.portionsTotal }}</td><td class="px-4 py-3">{{ dish.portionsLeft }}</td><td class="px-4 py-3">{{ dish.portionsOrdered }}</td><td class="px-4 py-3">{{ dish.toCollect }}</td><td class="px-4 py-3">{{ dish.pickedUp }}</td><td class="px-4 py-3">{{ dish.noShow }}</td></tr>}</tbody></table>
          </div>
        }
      </section>
    </main>
  `
})
export class PublisherPageComponent {
  private readonly menuItemsApi = inject(MenuItemsApiService);
  private readonly menusApi = inject(DailyMenusApiService);
  private readonly reportsApi = inject(ReportsApiService);
  readonly products = signal<Product[]>([]);
  /** The dish search, bound with [(ngModel)]. */
  readonly searchText = signal('');
  /** The dishes picked for the next menu; replaced, never mutated, so the view sees every change. */
  readonly selected = signal<ReadonlySet<string>>(new Set());
  /** The canteen's today from the API (D31): the default and the earliest menu date, and the default report date. */
  readonly today = signal('');
  readonly cutoff = signal('');
  /** The new menu's pickup windows, from the API's pickup settings (D3); empty until they load, so nothing publishes without slots. */
  readonly windows = signal<PickupWindow[]>([]);
  /** " with 12 pickup windows from 12:00 to 15:00", from the API's settings; empty until they load. */
  readonly pickupSummary = computed(() => {
    const windows = this.windows();
    if (!windows.length) return '';
    return `Students pick one of ${windows.length} pickup windows from ${windows[0].start.slice(0, 5)} to ${windows[windows.length - 1].end.slice(0, 5)}.`;
  });
  // Form values: writable signals, bound with [(ngModel)].
  readonly menuDate = signal('');
  readonly reportDate = signal('');
  readonly newName = signal('');
  readonly newCategory = signal('');
  readonly newPrice = signal<number | null>(null);
  readonly portions = signal(20);
  readonly capacity = signal(20);
  readonly saving = signal(false);
  readonly message = signal('');
  readonly error = signal('');
  readonly filteredProducts = computed(() => {
    const query = this.searchText().trim().toLowerCase();
    if (!query) return this.products();
    return this.products().filter(product =>
      product.name.toLowerCase().includes(query) ||
      product.category.toLowerCase().includes(query));
  });
  readonly report = signal<DailyReport | null>(null);
  readonly reportVisible = signal(false);
  readonly reportError = signal('');
  readonly reportLoading = signal(false);
  /** The AI forecast of the next working days (UC-10); a suggestion for the portions, never applied (R10). */
  readonly forecast = signal<DemandForecast | null>(null);
  readonly forecastError = signal('');
  /**
   * The forecast for the menu date in the units of the form: the day's total, and what that means per selected dish.
   * A plain division as a guide only; the publisher decides the portions.
   */
  readonly forecastHint = computed(() => {
    const day = this.forecast()?.days.find(item => item.date === this.menuDate());
    if (!day) return '';
    const dishes = this.selected().size;
    return dishes > 0
      ? `About ${day.portions} portions in total on ${formatMenuDate(day.date)}: roughly ${Math.ceil(day.portions / dishes)} per dish across the ${dishes} selected.`
      : `About ${day.portions} portions in total on ${formatMenuDate(day.date)}. Select dishes to see it per dish.`;
  });
  protected readonly format = formatMenuDate;

  /** The category's food mark beside a dish (D43). */
  fill(category: string): string {
    return FOOD_FILL[foodTone(category)];
  }

  constructor() {
    inject(CanteenApiService).getSettings().subscribe({
      next: settings => {
        this.today.set(settings.today);
        this.cutoff.set(settings.orderCutoffLocal.slice(0, 5));
        if (!this.menuDate()) this.menuDate.set(settings.today);
        if (!this.reportDate()) this.reportDate.set(settings.today);
        this.windows.set(pickupWindows(settings));
        this.capacity.set(settings.maxOrdersPerWindow);
      },
      error: (error: unknown) => this.notify('', problemMessage(error, 'The canteen settings could not be loaded.'))
    });
    this.loadProducts();
    inject(ForecastApiService).getForecast().subscribe({
      next: forecast => this.forecast.set(forecast),
      error: (error: unknown) => this.forecastError.set(problemMessage(error, 'The forecast could not be loaded.'))
    });
  }

  private loadProducts(): void {
    this.menuItemsApi.getProducts().pipe(catchError((error: unknown) => { this.notify('', problemMessage(error, 'Could not load active dishes.')); return of({ items: [] }); }))
      .subscribe(response => this.products.set(response.items));
  }

  createDish(): void {
    const name = this.newName().trim();
    const category = this.newCategory().trim();
    const price = Number(this.newPrice() ?? 0);
    if (!name || !category || price <= 0) {
      this.notify('', 'Enter a name, category and a price greater than zero.');
      return;
    }
    this.saving.set(true);
    this.menuItemsApi.create({ name, category, price }).subscribe({
      next: product => {
        this.products.update(items => [...items, product]);
        this.selected.update(ids => new Set(ids).add(product.id));
        this.newName.set('');
        this.newCategory.set('');
        this.newPrice.set(null);
        this.notify(`${product.name} created and selected for the next menu.`);
        this.saving.set(false);
      },
      error: (error: unknown) => { this.notify('', problemMessage(error, 'The dish could not be created.')); this.saving.set(false); }
    });
  }

  toggle(id: string): void {
    this.selected.update(ids => {
      const next = new Set(ids);
      if (!next.delete(id)) next.add(id);
      return next;
    });
  }

  loadReport(): void {
    this.reportLoading.set(true);
    this.reportError.set('');
    this.reportsApi.getDaily(this.reportDate()).subscribe({
      next: report => { this.report.set(report); this.reportVisible.set(true); this.reportLoading.set(false); },
      error: (error: unknown) => { this.report.set(null); this.reportError.set(problemMessage(error, 'The daily report could not be loaded.')); this.reportLoading.set(false); }
    });
  }

  publish(): void {
    this.saving.set(true);
    const date = this.menuDate();
    const entries = this.products().filter(product => this.selected().has(product.id)).map(product => ({ menuItemId: product.id, portionsTotal: Number(this.portions()) }));
    const slots = this.windows().map(window => ({ ...window, capacity: Number(this.capacity()) }));
    this.menusApi.publish({ date, entries, slots }).subscribe({
      next: () => { this.notify(`Daily menu for ${formatMenuDate(date)} published with ${entries.length} dish(es).`); this.saving.set(false); },
      error: (error: unknown) => { this.notify('', problemMessage(error, 'The menu could not be published.')); this.saving.set(false); }
    });
  }

  /** One banner at a time: a success clears the last error, and an error clears the last success. */
  private notify(message: string, error = ''): void {
    this.message.set(message);
    this.error.set(error);
  }
}
