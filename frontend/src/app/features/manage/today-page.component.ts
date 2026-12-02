import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { MenuItemsApiService } from '../../core/api/menu-items-api.service';
import { ReportsApiService } from '../../core/api/reports-api.service';
import { problemCode, problemMessage } from '../../core/api/api-error';
import { DailyReport, DailyReportSlot, MenuDish, Product } from '../../core/models/api.models';
import { CanteenClockStore } from '../../core/state/canteen-clock.store';
import { formatMenuDate, secondsOfDay } from '../../core/time/canteen-time';
import { servingLine } from '../menu/serving-line';
import { ButtonComponent } from '../../shared/ui/button.component';
import { TableComponent, TableFrameComponent } from '../../shared/ui/table.component';
import { ChartComponent } from '../../shared/ui/charts/chart.component';
import { ChartThemeStore } from '../../shared/ui/charts/chart-theme';
import { ChartSpec, columnChart, stackedBar } from '../../shared/ui/charts/chart-options';
import { KpiComponent } from '../../shared/ui/charts/kpi.component';

/** How often Today asks the API again while it is open (D51: a live page refreshes itself). */
export const TODAY_REFRESH_MS = 60_000;

/** A dish of today's line with what was ordered of it. */
interface TodayDish extends MenuDish {
  portionsOrdered: number;
}

/**
 * The manager's today as a dashboard (README §8.5, D51, step UI2): the canteen's day read from the kitchen side.
 * Today's report (UC-17) gives the KPI tiles, the status split of the portions cooked, the portions per dish (joined
 * to the dish list for the serving-line order) and the windows' bookings, the window now marked from the API's clock.
 * Every chart's numbers are also text: the tiles, the dish and window tables. The page asks the API again every
 * minute while open, and on Refresh; nothing here changes data, so no refresh ever interrupts an action.
 */
@Component({
  selector: 'cc-today-page',
  imports: [RouterLink, ButtonComponent, TableFrameComponent, TableComponent, ChartComponent, KpiComponent],
  template: `
    <main class="mx-auto max-w-[1400px] px-4 py-6 md:px-8 md:py-10 xl:px-12">
      <div class="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 class="font-display text-4xl font-bold text-fg md:text-5xl">Today</h1>
          @if (clock.day(); as day) {
            <p class="mt-2 text-base text-fg-muted">
              <span class="font-display font-semibold text-fg">{{ format(day.today) }}</span>.
              @if (clock.countdown()) { Students can order for another <span class="whitespace-nowrap font-display font-semibold text-fg">{{ clock.countdown() }}</span>, until {{ day.cutoff }}. }
              @else { Ordering for today closed at {{ day.cutoff }}. }
            </p>
          }
        </div>
        <div class="flex flex-wrap items-center gap-3">
          @if (updatedAt()) { <p class="text-sm text-fg-muted" data-updated>Updated <span class="font-display">{{ updatedAt() }}</span>, refreshes every minute</p> }
          <button ccButton variant="secondary" type="button" (click)="load(true)" [disabled]="loading()">{{ loading() ? 'Refreshing' : 'Refresh' }}</button>
        </div>
      </div>

      @if (error()) { <p role="alert" class="mt-8 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ error() }}</p> }

      @if (noMenu()) {
        <div class="mt-8 rounded-lg border border-dashed border-rim-strong bg-surface p-8">
          <p class="font-display text-xl font-bold text-fg">No menu is published for today.</p>
          <p class="mt-1 max-w-prose text-sm text-fg-muted">Students see nothing to order until there is one. Publish today’s menu, or a later day’s, in Menus.</p>
          <a ccButton routerLink="/manage/menus" class="mt-5 no-underline">Go to Menus</a>
        </div>
      } @else if (report(); as today) {
        <ul class="mt-8 grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-5" aria-label="Today in numbers">
          <li class="col-span-2 sm:col-span-1"><cc-kpi label="Ordered" pulse [value]="today.portionsOrdered" [of]="today.portionsTotal" /></li>
          <li><cc-kpi label="To collect" pulse [value]="today.toCollect" /></li>
          <li><cc-kpi label="Picked up" pulse [value]="today.pickedUp" /></li>
          <li><cc-kpi label="No-show" pulse [value]="today.noShow" /></li>
          <li><cc-kpi label="Turned away" pulse [value]="today.turnedAway" /></li>
        </ul>

        <section class="mt-8 rounded-lg border border-rim bg-surface p-4 md:p-6" aria-labelledby="split-heading">
          <h2 id="split-heading" class="font-display text-xl font-bold text-fg">Portions cooked</h2>
          <p class="mt-1 text-sm text-fg-muted">Each portion cooked today, by where it stands.</p>
          <cc-chart class="mt-4" [spec]="splitSpec()" />
        </section>

        <div class="mt-8 grid grid-cols-1 items-start gap-8 xl:grid-cols-[minmax(0,3fr)_minmax(0,2fr)]">
          <section class="rounded-lg border border-rim bg-surface p-4 md:p-6" aria-labelledby="line-heading">
            <h2 id="line-heading" class="font-display text-xl font-bold text-fg">Portions per dish</h2>
            @if (soldOut().length) {
              <p class="mt-1 text-sm text-fg"><span class="font-semibold text-soldout">Sold out:</span> {{ soldOut().join(', ') }}.</p>
            } @else {
              <p class="mt-1 text-sm text-fg-muted">No dish has sold out.</p>
            }
            @if (today.turnedAway > 0) {
              <p class="mt-1 text-sm text-fg"><span class="font-semibold">Turned away:</span> {{ today.turnedAway }} {{ today.turnedAway === 1 ? 'portion' : 'portions' }} students asked for when too few were left. {{ turnedAway().join(', ') }}.</p>
            }
            @if (line().length) {
              <cc-chart class="mt-4" [spec]="dishSpec()" />
              <cc-table-frame class="mt-4" label="Portions per dish">
                <table ccTable [stickyFirst]="true" data-dishes>
                  <thead><tr><th scope="col">Dish</th><th scope="col" class="text-right">Ordered</th><th scope="col" class="text-right">Left</th><th scope="col" class="text-right">Cooked</th></tr></thead>
                  <tbody>
                    @for (dish of line(); track dish.id) {
                      <tr>
                        <!-- The name wraps, the category and the sold-out label below it, so on a phone the numbers stay in view. -->
                        <td class="min-w-[9rem]">
                          <span class="block">{{ dish.name }}</span>
                          <span class="text-fg-muted">{{ dish.category }}</span>
                          @if (dish.portionsLeft <= 0) { <span class="ml-1 whitespace-nowrap rounded-sm bg-soldout-soft px-2 py-0.5 font-semibold text-soldout">Sold out</span> }
                        </td>
                        <td class="cc-num">{{ dish.portionsOrdered }}</td>
                        <td class="cc-num">{{ dish.portionsLeft }}</td>
                        <td class="cc-num">{{ dish.portionsTotal }}</td>
                      </tr>
                    }
                  </tbody>
                </table>
              </cc-table-frame>
            }
          </section>

          <section class="rounded-lg border border-rim bg-surface p-4 md:p-6" aria-labelledby="windows-heading">
            <h2 id="windows-heading" class="font-display text-xl font-bold text-fg">Pickup windows</h2>
            <p class="mt-1 text-sm text-fg-muted">Orders booked in each window, of its places.</p>
            @if (windows().length) {
              <cc-chart class="mt-4" [spec]="windowSpec()" />
              <!-- A day has up to 12 windows: the frame stops at about 7 rows and scrolls, its header in view. -->
              <cc-table-frame class="mt-4" label="Pickup windows" maxHeight="20rem">
                <table ccTable data-windows>
                  <thead><tr><th scope="col">Window</th><th scope="col" class="text-right">Booked</th><th scope="col" class="text-right">Places</th></tr></thead>
                  <tbody>
                    @for (window of windows(); track window.start; let index = $index) {
                      <tr [attr.aria-current]="index === nowWindow() ? 'time' : null">
                        <td>
                          <span class="whitespace-nowrap font-display">{{ window.start.slice(0, 5) }} to {{ window.end.slice(0, 5) }}</span>
                          @if (index === nowWindow()) { <span class="ml-1 rounded-sm bg-sunken px-2 py-0.5 font-semibold text-fg">Now</span> }
                        </td>
                        <td class="cc-num">{{ window.booked >= window.capacity ? 'Full, ' + window.booked : window.booked }}</td>
                        <td class="cc-num">{{ window.capacity }}</td>
                      </tr>
                    }
                  </tbody>
                </table>
              </cc-table-frame>
            } @else {
              <p class="mt-4 text-sm text-fg-muted">Today’s menu has no pickup windows.</p>
            }
          </section>
        </div>
      } @else if (loading()) {
        <p class="mt-8 text-sm text-fg-muted">Loading today’s orders.</p>
      }
    </main>
  `
})
export class TodayPageComponent {
  private readonly reports = inject(ReportsApiService);
  private readonly menuItems = inject(MenuItemsApiService);
  private readonly themes = inject(ChartThemeStore);
  protected readonly clock = inject(CanteenClockStore);
  protected readonly format = formatMenuDate;

  readonly report = signal<DailyReport | null>(null);
  readonly products = signal<Product[]>([]);
  readonly noMenu = signal(false);
  /** True while Refresh runs (its label says so); a refresh of its own runs quietly. */
  readonly loading = signal(false);
  readonly error = signal('');
  /** The API's time of the last answer, "10:42". */
  readonly updatedAt = signal('');
  private asking = false;

  /** The report's dishes joined to the dish list for category and price; a dish missing from the list shows as Other. */
  readonly dishes = computed<TodayDish[]>(() => {
    const byId = new Map(this.products().map(product => [product.id, product]));
    return (this.report()?.dishes ?? []).map(dish => {
      const product = byId.get(dish.menuItemId);
      return {
        id: dish.menuItemId, name: dish.name ?? product?.name ?? 'Unnamed dish', category: product?.category ?? 'Other',
        price: product?.price ?? 0, isActive: product?.isActive ?? true, description: product?.description ?? '',
        allergens: product?.allergens ?? [], portionsLeft: dish.portionsLeft, portionsTotal: dish.portionsTotal,
        portionsOrdered: dish.portionsOrdered
      };
    });
  });
  /** The dishes in serving-line order (soup, main, side, dessert, then the rest; by name in each). */
  readonly line = computed(() => servingLine(this.dishes()).flatMap(group => group.dishes) as TodayDish[]);
  readonly soldOut = computed(() => this.dishes().filter(dish => dish.portionsLeft <= 0).map(dish => dish.name).sort((a, b) => a.localeCompare(b)));
  /** Each dish that turned portions away (R19, D47), by name, with how many: "Tomato soup: 11". */
  readonly turnedAway = computed(() => (this.report()?.dishes ?? [])
    .filter(dish => dish.turnedAway > 0)
    .map(dish => `${dish.name ?? 'Unnamed dish'}: ${dish.turnedAway}`)
    .sort((a, b) => a.localeCompare(b)));
  /** The windows by start time (the API returns them so; sorted again, rule 6). */
  readonly windows = computed<DailyReportSlot[]>(() => [...(this.report()?.slots ?? [])].sort((a, b) => a.start.localeCompare(b.start)));
  /** The window the API's clock is in now, or -1; a number, so the chart is redrawn only when it changes. */
  readonly nowWindow = computed(() => {
    const now = this.clock.nowSeconds();
    if (now === null) return -1;
    return this.windows().findIndex(window => secondsOfDay(window.start) <= now && now < secondsOfDay(window.end));
  });

  /** One bar of every portion cooked, split into picked up, to collect, no-show and left. */
  readonly splitSpec = computed<ChartSpec>(() => {
    const today = this.report()!;
    const spec = stackedBar({
      title: 'Portions cooked today',
      categories: ['Cooked'],
      series: [
        { name: 'Picked up', values: [today.pickedUp], tone: 'ok' },
        { name: 'To collect', values: [today.toCollect], tone: 'series-1' },
        { name: 'No-show', values: [today.noShow], tone: 'danger' },
        { name: 'Left', values: [Math.max(0, today.portionsTotal - today.portionsOrdered)], tone: 'series-2' }
      ],
      theme: this.themes.theme()
    });
    return { ...spec, height: '5rem' };
  });
  /** Each dish as one bar of ordered and left, in serving-line order; a sold-out dish says so in its label. */
  readonly dishSpec = computed<ChartSpec>(() => stackedBar({
    title: 'Portions per dish',
    categories: this.line().map(dish => (dish.portionsLeft <= 0 ? `${dish.name} (sold out)` : dish.name)),
    series: [
      { name: 'Ordered', values: this.line().map(dish => dish.portionsOrdered), tone: 'series-1' },
      { name: 'Left', values: this.line().map(dish => Math.max(0, dish.portionsLeft)), tone: 'series-2' }
    ],
    theme: this.themes.theme()
  }));
  /** Each window as a column of its bookings over its places, the window now in the strong step. */
  readonly windowSpec = computed<ChartSpec>(() => {
    const windows = this.windows();
    const now = this.nowWindow();
    return columnChart({
      title: 'Orders booked per pickup window',
      valueName: 'Booked',
      categories: windows.map(window => window.start.slice(0, 5)),
      values: windows.map(window => window.booked),
      capacity: windows.map(window => window.capacity),
      ...(now >= 0 ? { highlight: now, highlightName: 'Window now' } : {}),
      theme: this.themes.theme()
    });
  });

  constructor() {
    this.load(true);
    const timer = setInterval(() => this.load(false), TODAY_REFRESH_MS);
    inject(DestroyRef).onDestroy(() => clearInterval(timer));
  }

  /**
   * The clock first (today's date and time), then today's report and the dishes together. `shown` is Refresh (or the
   * first load), whose button says it is running; the minute's refresh is quiet and skipped while another one runs.
   * A failed refresh keeps the numbers already shown, under the message; *Updated* says how old they are.
   */
  load(shown: boolean): void {
    if (this.asking) return;
    this.asking = true;
    if (shown) this.loading.set(true);
    const done = () => { this.asking = false; this.loading.set(false); };
    this.clock.load().subscribe({
      next: settings => forkJoin([this.reports.getDaily(settings.today), this.menuItems.getAll()]).subscribe({
        next: ([report, products]) => {
          done();
          this.report.set(report);
          this.products.set(products.items);
          this.noMenu.set(false);
          this.error.set('');
          this.updatedAt.set(settings.nowLocal.slice(0, 5));
        },
        error: (error: unknown) => {
          done();
          if (problemCode(error) === 'DailyMenu.NotFound') {
            this.report.set(null);
            this.noMenu.set(true);
            this.error.set('');
            this.updatedAt.set(settings.nowLocal.slice(0, 5));
            return;
          }
          this.error.set(problemMessage(error, 'Today’s orders could not be loaded. Try Refresh.'));
        }
      }),
      error: (error: unknown) => { done(); this.error.set(problemMessage(error, 'The canteen settings could not be loaded. Try Refresh.')); }
    });
  }
}
