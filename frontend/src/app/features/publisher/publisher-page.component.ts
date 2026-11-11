import { Component, computed, inject, input, signal } from '@angular/core';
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
import { PickupWindow, pickupWindows } from '../../core/time/canteen-time';

@Component({
  selector: 'cc-publisher-page',
  imports: [FormsModule, DecimalPipe, DemandForecastComponent],
  template: `
    <main class="mx-auto max-w-[1500px] px-12 py-10">
      <div class="flex items-end justify-between">
        <div><p class="text-sm font-bold uppercase tracking-[.16em] text-brand">Publisher workspace</p><h1 class="mt-2 text-4xl font-extrabold tracking-[-.03em] text-ink">Build a daily menu</h1><p class="mt-3 text-sm text-muted">Create dishes, choose the menu items and publish them{{ pickupSummary() }}.</p></div>
        <div class="rounded-xl bg-white px-5 py-4 text-right shadow-card"><p class="text-xs text-muted">Menu date</p><input [(ngModel)]="menuDate" (ngModelChange)="report.set(null)" type="date" [min]="today()" class="mt-1 border-0 text-sm font-bold text-ink outline-none"></div>
      </div>
      @if (message()) { <div class="mt-8 rounded-2xl border border-emerald-100 bg-emerald-50 p-4 text-sm font-semibold text-emerald-700">{{ message() }}</div> }
      @if (error()) { <div class="mt-8 rounded-2xl border border-red-100 bg-red-50 p-4 text-sm font-semibold text-red-700">{{ error() }}</div> }
      <div class="mt-10 grid grid-cols-[390px_minmax(0,1fr)] gap-8">
        <section class="rounded-2xl bg-white p-7 shadow-card">
          <p class="text-xs font-bold uppercase tracking-[.16em] text-brand">New dish</p><h2 class="mt-2 text-2xl font-extrabold text-ink">Create a menu item</h2>
          <div class="mt-7 space-y-4">
            <label class="block"><span class="text-xs font-bold text-muted">Dish name</span><input [(ngModel)]="newName" placeholder="e.g. Chicken schnitzel" class="mt-2 h-12 w-full rounded-xl bg-canvas px-4 text-sm outline-none ring-1 ring-transparent focus:bg-white focus:ring-brand/30"></label>
            <label class="block"><span class="text-xs font-bold text-muted">Category</span><input [(ngModel)]="newCategory" placeholder="Main, Soup, Dessert..." class="mt-2 h-12 w-full rounded-xl bg-canvas px-4 text-sm outline-none ring-1 ring-transparent focus:bg-white focus:ring-brand/30"></label>
            <label class="block"><span class="text-xs font-bold text-muted">Price (RON)</span><input [(ngModel)]="newPrice" type="number" min="0.01" step="0.01" class="mt-2 h-12 w-full rounded-xl bg-canvas px-4 text-sm outline-none ring-1 ring-transparent focus:bg-white focus:ring-brand/30"></label>
            <button (click)="createDish()" [disabled]="saving()" class="h-12 w-full rounded-xl bg-ink text-sm font-bold text-white transition hover:bg-slate-700 disabled:opacity-50">{{ saving() ? 'Creating...' : 'Create dish' }}</button>
          </div>
        </section>
        <section class="rounded-2xl bg-white p-7 shadow-card">
          <div class="flex items-start justify-between"><div><p class="text-xs font-bold uppercase tracking-[.16em] text-brand">Menu builder</p><h2 class="mt-2 text-2xl font-extrabold text-ink">Select dishes to publish</h2></div><span class="rounded-full bg-[#fff0ea] px-3 py-2 text-xs font-bold text-brand">{{ selected().size }} selected</span></div>
          <div class="mt-7 grid grid-cols-3 gap-4">
            @for (product of filteredProducts(); track product.id) {
              <button (click)="toggle(product.id)" [class]="selected().has(product.id) ? 'border-brand bg-orange-50' : 'border-slate-100 bg-canvas'" class="rounded-2xl border p-4 text-left transition hover:border-brand">
                <div class="flex items-start justify-between"><span class="text-2xl">🍛</span><span [class]="selected().has(product.id) ? 'bg-brand text-white' : 'bg-white text-transparent'" class="grid h-6 w-6 place-items-center rounded-full text-xs">✓</span></div><p class="mt-4 truncate text-sm font-bold text-ink">{{ product.name }}</p><p class="mt-1 text-xs text-muted">{{ product.category }} · {{ product.price | number:'1.2-2' }} RON</p>
              </button>
            } @empty { <div class="col-span-3 rounded-2xl bg-canvas p-12 text-center text-sm text-muted">No active dishes yet. Create the first one on the left.</div> }
          </div>
          <div class="mt-8 grid grid-cols-2 gap-4 border-t border-slate-100 pt-7">
            <label><span class="text-xs font-bold text-muted">Portions per dish</span><input [(ngModel)]="portions" type="number" min="1" class="mt-2 h-12 w-full rounded-xl bg-canvas px-4 text-sm outline-none"></label>
            <label><span class="text-xs font-bold text-muted">Pickup capacity / slot</span><input [(ngModel)]="capacity" type="number" min="1" class="mt-2 h-12 w-full rounded-xl bg-canvas px-4 text-sm outline-none"></label>
          </div>
          <button (click)="publish()" [disabled]="saving() || selected().size === 0 || windows().length === 0" class="mt-6 h-14 w-full rounded-2xl bg-brand text-sm font-extrabold text-white shadow-lg shadow-brand/20 transition hover:bg-brand-dark disabled:cursor-not-allowed disabled:opacity-50">Publish daily menu <span class="ml-1">→</span></button>
        </section>
      </div>
      <cc-demand-forecast class="mt-8 block" [forecast]="forecast()" [error]="forecastError()" [selectedDate]="menuDate()" />
      <section class="mt-8 rounded-2xl bg-white p-7 shadow-card">
        <div class="flex items-center justify-between">
          <div><p class="text-xs font-bold uppercase tracking-[.16em] text-brand">Operations</p><h2 class="mt-2 text-2xl font-extrabold text-ink">Daily report</h2><p class="mt-1 text-sm text-muted">Track demand, pickups and remaining portions for the selected date.</p></div>
          <div class="flex items-center gap-3">
            @if (report()) { <button (click)="reportVisible.set(!reportVisible())" class="rounded-xl border border-slate-200 px-5 py-3 text-sm font-bold text-ink transition hover:border-brand hover:text-brand">{{ reportVisible() ? 'Hide report' : 'Show report' }}</button> }
            <button (click)="loadReport()" [disabled]="reportLoading()" class="rounded-xl bg-ink px-5 py-3 text-sm font-bold text-white transition hover:bg-slate-700 disabled:opacity-50">{{ reportLoading() ? 'Loading...' : 'Generate report' }}</button>
          </div>
        </div>
        @if (reportError()) { <p class="mt-5 rounded-xl bg-red-50 p-4 text-sm font-semibold text-red-700">{{ reportError() }}</p> }
        @if (reportVisible() && report(); as dailyReport) {
          <div class="mt-7 grid grid-cols-5 gap-4">
            <div class="rounded-xl bg-canvas p-4"><p class="text-xs text-muted">Total portions</p><p class="mt-2 text-2xl font-extrabold text-ink">{{ dailyReport.portionsTotal }}</p></div>
            <div class="rounded-xl bg-canvas p-4"><p class="text-xs text-muted">Ordered</p><p class="mt-2 text-2xl font-extrabold text-ink">{{ dailyReport.portionsOrdered }}</p></div>
            <div class="rounded-xl bg-canvas p-4"><p class="text-xs text-muted">To collect</p><p class="mt-2 text-2xl font-extrabold text-brand">{{ dailyReport.toCollect }}</p></div>
            <div class="rounded-xl bg-canvas p-4"><p class="text-xs text-muted">Picked up</p><p class="mt-2 text-2xl font-extrabold text-emerald-600">{{ dailyReport.pickedUp }}</p></div>
            <div class="rounded-xl bg-canvas p-4"><p class="text-xs text-muted">No-show</p><p class="mt-2 text-2xl font-extrabold text-slate-500">{{ dailyReport.noShow }}</p></div>
          </div>
          <div class="mt-6 overflow-hidden rounded-xl border border-slate-100">
            <table class="w-full text-left text-sm"><thead class="bg-canvas text-xs uppercase tracking-wider text-muted"><tr><th class="px-4 py-3">Dish</th><th class="px-4 py-3">Total</th><th class="px-4 py-3">Left</th><th class="px-4 py-3">Ordered</th><th class="px-4 py-3">To collect</th><th class="px-4 py-3">Picked up</th><th class="px-4 py-3">No-show</th></tr></thead><tbody class="divide-y divide-slate-100">@for (dish of dailyReport.dishes; track dish.menuItemId) {<tr><td class="px-4 py-3 font-bold text-ink">{{ dish.name || 'Unnamed dish' }}</td><td class="px-4 py-3 text-muted">{{ dish.portionsTotal }}</td><td class="px-4 py-3 text-muted">{{ dish.portionsLeft }}</td><td class="px-4 py-3 text-muted">{{ dish.portionsOrdered }}</td><td class="px-4 py-3 text-muted">{{ dish.toCollect }}</td><td class="px-4 py-3 text-muted">{{ dish.pickedUp }}</td><td class="px-4 py-3 text-muted">{{ dish.noShow }}</td></tr>}</tbody></table>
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
  readonly searchText = input('');
  /** The dishes picked for the next menu; replaced, never mutated, so the view sees every change. */
  readonly selected = signal<ReadonlySet<string>>(new Set());
  /** The canteen's today from the API (D31): the default and the earliest menu date. */
  readonly today = signal('');
  /** The new menu's pickup windows, from the API's pickup settings (D3); empty until they load, so nothing publishes without slots. */
  readonly windows = signal<PickupWindow[]>([]);
  /** " with 12 pickup windows from 12:00 to 15:00", from the API's settings; empty until they load. */
  readonly pickupSummary = computed(() => {
    const windows = this.windows();
    if (!windows.length) return '';
    return ` with ${windows.length} pickup windows from ${windows[0].start.slice(0, 5)} to ${windows[windows.length - 1].end.slice(0, 5)}`;
  });
  // Form values: writable signals, bound with [(ngModel)].
  readonly menuDate = signal('');
  readonly newName = signal('');
  readonly newCategory = signal('');
  readonly newPrice = signal(0);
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

  constructor() {
    inject(CanteenApiService).getSettings().subscribe({
      next: settings => {
        this.today.set(settings.today);
        if (!this.menuDate()) this.menuDate.set(settings.today);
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
    const price = Number(this.newPrice());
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
        this.newPrice.set(0);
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
    this.reportsApi.getDaily(this.menuDate()).subscribe({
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
      next: () => { this.notify(`Daily menu for ${date} published with ${entries.length} dish(es).`); this.saving.set(false); },
      error: (error: unknown) => { this.notify('', problemMessage(error, 'The menu could not be published.')); this.saving.set(false); }
    });
  }

  /** One banner at a time: a success clears the last error, and an error clears the last success. */
  private notify(message: string, error = ''): void {
    this.message.set(message);
    this.error.set(error);
  }
}
