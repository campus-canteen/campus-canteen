import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { MenuItemsApiService } from '../../core/api/menu-items-api.service';
import { ReportsApiService } from '../../core/api/reports-api.service';
import { problemCode, problemMessage } from '../../core/api/api-error';
import { DailyReport, DailyReportSlot, MenuDish, Product } from '../../core/models/api.models';
import { CanteenClockStore } from '../../core/state/canteen-clock.store';
import { formatMenuDate, secondsOfDay, windowText } from '../../core/time/canteen-time';
import { servingLine } from '../menu/serving-line';
import { ButtonComponent } from '../../shared/ui/button.component';
import { TableComponent, TableFrameComponent } from '../../shared/ui/table.component';
import { ChartComponent } from '../../shared/ui/charts/chart.component';
import { ChartThemeStore } from '../../shared/ui/charts/chart-theme';
import { ChartSpec, fitsPie, groupedBars, pieChart, stackedBar } from '../../shared/ui/charts/chart-options';
import { ChartChoiceComponent } from '../../shared/ui/charts/chart-choice.component';
import { KpiComponent } from '../../shared/ui/charts/kpi.component';
import { ChartChoiceStore, ChartForm } from '../../core/state/chart-choice.store';
import { WINDOW_FORMS, windowChart } from './window-chart';
import { MANAGE_WORDS, soldOutName } from './manage-words';
import { categoryLabel } from '../../shared/ui/food';
import { TakingsComponent } from './takings.component';
import { RonPipe } from '../../shared/ui/ron.pipe';

/** The forms of Today's split of the portions cooked (D54): one whole, so a donut or a pie too. */
export const SPLIT_FORMS: readonly ChartForm[] = ['bar', 'donut', 'pie'];

/** How often Today asks the API again while it is open (D51: a live page refreshes itself). */
export const TODAY_REFRESH_MS = 60_000;

/** The split chart's title, in every form. */
const SPLIT_TITLE = $localize`:@@today.splitChart:Portions cooked today`;
/** The category of a dish the list no longer holds. */
const OTHER_CATEGORY = $localize`:@@today.otherCategory:Other`;

/** A dish of today's line with what was ordered of it; a report carries no share of an order (R29). */
interface TodayDish extends Omit<MenuDish, 'maxPerOrder'> {
  portionsOrdered: number;
  /** Sprint 9 item 2: cooked and left over (never ordered or cancelled), not collected, the two together, and what the no-shows were ordered at. */
  leftover: number;
  noShow: number;
  wasted: number;
  noShowValue: number;
}

/**
 * The manager's today as a dashboard (README §8.5, D51, step UI2): the canteen's day read from the kitchen side.
 * Today's report (UC-17) gives the KPI tiles, the status split of the portions cooked, the portions per dish (joined
 * to the dish list for the serving-line order) and the windows' bookings, the window now marked from the API's clock.
 * Every chart's numbers are also text: the tiles, the dish and window tables. Each chart's form is the viewer's (D54,
 * *Show as*, remembered per browser): the table, the words and the refresh stay whatever the form. The page asks the
 * API again every minute while open, and on Refresh; nothing here changes data, so no refresh ever interrupts an action.
 */
@Component({
  selector: 'cc-today-page',
  imports: [RouterLink, ButtonComponent, TableFrameComponent, TableComponent, ChartComponent, ChartChoiceComponent, KpiComponent, TakingsComponent, RonPipe],
  template: `
    <main class="mx-auto max-w-[1400px] px-4 py-6 md:px-8 md:py-8 xl:px-12">
      <div class="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 class="font-display text-page font-bold text-fg" i18n="@@nav.today">Today</h1>
          @if (clock.day(); as day) {
            <p class="mt-2 text-base text-fg-muted">
              @if (clock.countdown()) { <ng-container i18n="@@today.introOpen"><span class="font-display font-semibold text-fg">{{ format(day.today) }}</span>. Students can order for another <span class="whitespace-nowrap font-display font-semibold text-fg">{{ clock.countdown() }}</span>, until {{ day.cutoff }}.</ng-container> }
              @else { <ng-container i18n="@@today.introClosed"><span class="font-display font-semibold text-fg">{{ format(day.today) }}</span>. Ordering for today closed at {{ day.cutoff }}.</ng-container> }
            </p>
          }
        </div>
        <div class="flex flex-wrap items-center gap-3">
          @if (updatedAt()) { <p class="text-sm text-fg-muted" data-updated i18n="@@today.updated">Updated <span class="font-display">{{ updatedAt() }}</span>, refreshes every minute</p> }
          <button ccButton variant="secondary" type="button" (click)="load(true)" [disabled]="loading()">@if (loading()) { <ng-container i18n="@@counter.refreshing">Refreshing</ng-container> } @else { <ng-container i18n="@@counter.refresh">Refresh</ng-container> }</button>
        </div>
      </div>

      @if (error()) { <p role="alert" class="mt-8 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ error() }}</p> }

      @if (noMenu()) {
        <div class="mt-6 rounded-lg border border-dashed border-rim-strong bg-surface p-8">
          <p class="font-display text-xl font-bold text-fg" i18n="@@counter.noMenu">No menu is published for today.</p>
          <p class="mt-1 max-w-prose text-sm text-fg-muted" i18n="@@today.noMenuHint">Students see nothing to order until there is one. Publish today’s menu, or a later day’s, in Menus.</p>
          <a ccButton routerLink="/manage/menus" class="mt-5 no-underline" i18n="@@today.goToMenus">Go to Menus</a>
        </div>
      } @else if (report(); as today) {
        <ul class="cc-kpis mt-6 grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-5" aria-label="Today in numbers" i18n-aria-label="@@today.inNumbers">
          <li class="col-span-2 sm:col-span-1"><cc-kpi label="Ordered" i18n-label="@@manage.ordered" pulse [value]="today.portionsOrdered" [of]="today.portionsTotal" /></li>
          <li><cc-kpi label="To collect" i18n-label="@@manage.toCollect" pulse [value]="today.toCollect" /></li>
          <li><cc-kpi label="Picked up" i18n-label="@@manage.pickedUp" pulse [value]="today.pickedUp" /></li>
          <li><cc-kpi label="No-show" i18n-label="@@manage.noShow" pulse [value]="today.noShow" /></li>
          <li><cc-kpi label="Turned away" i18n-label="@@manage.turnedAway" pulse [value]="today.turnedAway" /></li>
        </ul>

        <!-- Two columns that each fill on their own, so a short panel never leaves a hole beside a tall one. -->
        <div class="mt-6 grid grid-cols-1 items-start gap-6 xl:grid-cols-[minmax(0,3fr)_minmax(0,2fr)]">
          <div class="grid min-w-0 gap-6">
            <section class="rounded-lg border border-rim bg-surface p-4 lg:p-5" aria-labelledby="split-heading">
              <div class="flex flex-wrap items-center justify-between gap-x-4 gap-y-2">
                <h2 id="split-heading" class="font-display text-section font-bold text-fg" i18n="@@today.portionsCooked">Portions cooked</h2>
                <cc-chart-choice chartId="today-split" [forms]="splitForms" />
              </div>
              <p class="mt-1 text-sm text-fg-muted" i18n="@@today.splitHint">Each portion cooked today, by where it stands.</p>
              <cc-chart class="mt-4" [spec]="splitSpec()" />
            </section>
            <section class="rounded-lg border border-rim bg-surface p-4 lg:p-5" aria-labelledby="line-heading">
              <div class="flex flex-wrap items-center justify-between gap-x-4 gap-y-2">
                <h2 id="line-heading" class="font-display text-section font-bold text-fg" i18n="@@manage.portionsPerDish">Portions per dish</h2>
                @if (line().length) { <cc-chart-choice chartId="today-dishes" [forms]="dishForms()" /> }
              </div>
              @if (soldOut().length) {
                <p class="mt-1 text-sm text-fg" i18n="@@today.soldOut"><span class="font-semibold text-soldout">Sold out:</span> {{ soldOut().join(', ') }}.</p>
              } @else {
                <p class="mt-1 text-sm text-fg-muted" i18n="@@today.noneSoldOut">No dish has sold out.</p>
              }
              @if (today.turnedAway > 0) {
                <p class="mt-1 text-sm text-fg"><ng-container i18n="@@today.turnedAway">{today.turnedAway, plural, =1 {<span class="font-semibold">Turned away:</span> 1 portion students asked for when too few were left.} other {<span class="font-semibold">Turned away:</span> {{ today.turnedAway }} portions students asked for when too few were left.}}</ng-container>&ngsp;{{ turnedAway().join(', ') }}.</p>
              }
              @if (line().length) {
                <cc-chart class="mt-4" [spec]="dishSpec()" />
                <cc-table-frame class="mt-4" label="Portions per dish" i18n-label="@@manage.portionsPerDish">
                  <table ccTable [stickyFirst]="true" data-dishes>
                    <thead><tr><th scope="col" i18n="@@dishes.dish">Dish</th><th scope="col" class="text-right" i18n="@@manage.ordered">Ordered</th><th scope="col" class="text-right" i18n="@@manage.left">Left</th><th scope="col" class="text-right" i18n="@@manage.cooked">Cooked</th></tr></thead>
                    <tbody>
                      @for (dish of line(); track dish.id) {
                        <tr>
                          <!-- The name wraps, the category and the sold-out label below it, so on a phone the numbers stay in view. -->
                          <td class="min-w-[9rem]">
                            <span class="block">{{ dish.name }}</span>
                            <span class="text-fg-muted">{{ categoryLabel(dish.category) }}</span>
                            @if (dish.portionsLeft <= 0) { <span class="ml-1 whitespace-nowrap rounded-sm bg-soldout-soft px-2 py-0.5 font-semibold text-soldout" i18n="@@dish.soldOut">Sold out</span> }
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
            <section class="rounded-lg border border-rim bg-surface p-4 lg:p-5" aria-labelledby="waste-heading" data-waste>
              <h2 id="waste-heading" class="font-display text-section font-bold text-fg" i18n="@@today.waste">Waste</h2>
              @if (pickupOver()) {
                <p class="mt-1 text-sm text-fg" data-waste-sentence i18n="@@today.wasteSentence">Portions wasted today: <span class="font-display font-semibold">{{ today.wasted }}</span> ({{ today.leftover }} left over, {{ today.noShow }} not collected). The no-shows were ordered at <span class="whitespace-nowrap font-display font-semibold">{{ today.noShowValue | ron }}</span>.</p>
                @if (today.toCollect > 0) {
                  <p class="mt-1 text-sm text-fg-muted" data-waste-unmarked i18n="@@today.wasteUnmarked">Orders the counter has not marked yet are not counted.</p>
                }
                <cc-table-frame class="mt-4" label="Waste per dish" i18n-label="@@today.wastePerDish">
                  <table ccTable [stickyFirst]="true" data-waste-dishes>
                    <thead><tr><th scope="col" i18n="@@dishes.dish">Dish</th><th scope="col" class="text-right" i18n="@@manage.leftover">Leftover</th><th scope="col" class="text-right" i18n="@@manage.noShow">No-show</th><th scope="col" class="text-right" i18n="@@manage.wasted">Wasted</th><th scope="col" class="whitespace-nowrap text-right" i18n="@@manage.noShowValue">No-show value</th></tr></thead>
                    <tbody>
                      @for (dish of line(); track dish.id) {
                        <tr>
                          <td class="min-w-[9rem]">{{ dish.name }}</td>
                          <td class="cc-num">{{ dish.leftover }}</td>
                          <td class="cc-num">{{ dish.noShow }}</td>
                          <td class="cc-num">{{ dish.wasted }}</td>
                          <td class="cc-num whitespace-nowrap">{{ dish.noShowValue | ron }}</td>
                        </tr>
                      }
                    </tbody>
                  </table>
                </cc-table-frame>
              } @else if (lastWindowEnd(); as end) {
                <p class="mt-1 text-sm text-fg-muted" data-waste-later i18n="@@today.wasteLater">What was wasted shows here once the last pickup window ends, at {{ end }}.</p>
              } @else {
                <p class="mt-1 text-sm text-fg-muted" data-waste-later i18n="@@today.wasteNoWindows">What was wasted shows here once today’s pickup windows have ended.</p>
              }
            </section>
          </div>
          <div class="grid min-w-0 gap-6">
            <section class="rounded-lg border border-rim bg-surface p-4 lg:p-5" aria-labelledby="takings-heading" data-today-takings>
              <cc-takings [takings]="today.takings" chartId="today-takings" headingId="takings-heading" what="today-takings" [from]="today.date" />
            </section>
            <section class="rounded-lg border border-rim bg-surface p-4 lg:p-5" aria-labelledby="windows-heading">
              <div class="flex flex-wrap items-center justify-between gap-x-4 gap-y-2">
                <h2 id="windows-heading" class="font-display text-section font-bold text-fg" i18n="@@manage.pickupWindows">Pickup windows</h2>
                @if (windows().length) { <cc-chart-choice chartId="today-windows" [forms]="windowForms" /> }
              </div>
              <p class="mt-1 text-sm text-fg-muted" i18n="@@manage.windowsHint">Orders booked in each window, of its places.</p>
              @if (windows().length) {
                <cc-chart class="mt-4" [spec]="windowSpec()" />
                <!-- A day has up to 12 windows: the frame stops at about 7 rows and scrolls, its header in view. -->
                <cc-table-frame class="mt-4" label="Pickup windows" i18n-label="@@manage.pickupWindows" maxHeight="20rem">
                  <table ccTable data-windows>
                    <thead><tr><th scope="col" i18n="@@manage.window">Window</th><th scope="col" class="text-right" i18n="@@manage.booked">Booked</th><th scope="col" class="text-right" i18n="@@chart.places">Places</th></tr></thead>
                    <tbody>
                      @for (window of windows(); track window.start; let index = $index) {
                        <tr [attr.aria-current]="index === nowWindow() ? 'time' : null">
                          <td>
                            <span class="whitespace-nowrap font-display">{{ windowLabel(window.start, window.end) }}</span>
                            @if (index === nowWindow()) { <span class="ml-1 rounded-sm bg-sunken px-2 py-0.5 font-semibold text-fg" i18n="@@counter.now">Now</span> }
                          </td>
                          <td class="cc-num">@if (window.booked >= window.capacity) { <ng-container i18n="@@manage.fullBooked">Full, {{ window.booked }}</ng-container> } @else { {{ window.booked }} }</td>
                          <td class="cc-num">{{ window.capacity }}</td>
                        </tr>
                      }
                    </tbody>
                  </table>
                </cc-table-frame>
              } @else {
                <p class="mt-4 text-sm text-fg-muted" i18n="@@today.noWindows">Today’s menu has no pickup windows.</p>
              }
            </section>
          </div>
        </div>
      } @else if (loading()) {
        <p class="mt-8 text-sm text-fg-muted" i18n="@@counter.loading">Loading today’s orders.</p>
      }
    </main>
  `
})
export class TodayPageComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly reports = inject(ReportsApiService);
  private readonly menuItems = inject(MenuItemsApiService);
  private readonly themes = inject(ChartThemeStore);
  private readonly choices = inject(ChartChoiceStore);
  protected readonly clock = inject(CanteenClockStore);
  protected readonly splitForms = SPLIT_FORMS;
  protected readonly windowForms = WINDOW_FORMS;
  protected readonly format = formatMenuDate;
  protected readonly windowLabel = windowText;
  protected readonly categoryLabel = categoryLabel;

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
        id: dish.menuItemId, name: dish.name ?? product?.name ?? MANAGE_WORDS.unnamedDish, category: product?.category ?? OTHER_CATEGORY,
        price: product?.price ?? 0, isActive: product?.isActive ?? true, description: product?.description ?? '',
        allergens: product?.allergens ?? [], portionsLeft: dish.portionsLeft, portionsTotal: dish.portionsTotal,
        portionsOrdered: dish.portionsOrdered, leftover: dish.leftover, noShow: dish.noShow, wasted: dish.wasted,
        noShowValue: dish.noShowValue
      };
    });
  });
  /** The dishes in serving-line order (soup, main, side, dessert, then the rest; by name in each). */
  readonly line = computed(() => servingLine(this.dishes()).flatMap(group => group.dishes));
  readonly soldOut = computed(() => this.dishes().filter(dish => dish.portionsLeft <= 0).map(dish => dish.name).sort((a, b) => a.localeCompare(b)));
  /** Each dish that turned portions away (R19, D47), by name, with how many: "Tomato soup: 11". */
  readonly turnedAway = computed(() => (this.report()?.dishes ?? [])
    .filter(dish => dish.turnedAway > 0)
    .map(dish => `${dish.name ?? MANAGE_WORDS.unnamedDish}: ${dish.turnedAway}`)
    .sort((a, b) => a.localeCompare(b)));
  /** The windows by start time (the API returns them so; sorted again, rule 6). */
  readonly windows = computed<DailyReportSlot[]>(() => [...(this.report()?.slots ?? [])].sort((a, b) => a.start.localeCompare(b.start)));
  /** The window the API's clock is in now, or -1; a number, so the chart is redrawn only when it changes. */
  readonly nowWindow = computed(() => {
    const now = this.clock.nowSeconds();
    if (now === null) return -1;
    return this.windows().findIndex(window => secondsOfDay(window.start) <= now && now < secondsOfDay(window.end));
  });

  /** The end of today's last pickup window, "13:30", or '' with no window. */
  readonly lastWindowEnd = computed(() => this.windows().at(-1)?.end.slice(0, 5) ?? '');
  /**
   * True once the API's clock is past the end of the last pickup window (Sprint 9 item 2): only then is what was not
   * collected wasted, so the waste shows. False with no window or before the clock is read.
   */
  readonly pickupOver = computed(() => {
    const now = this.clock.nowSeconds();
    const last = this.windows().at(-1);
    return now !== null && last !== undefined && now >= secondsOfDay(last.end);
  });

  /** The form each chart is shown in: the viewer's choice when the chart offers it now, else its default (D54). */
  readonly splitForm = computed(() => this.choices.form('today-split', SPLIT_FORMS));
  /** *Share* only with 2 to 8 dishes: a pie of one dish says nothing, and past 8 the slices are too thin. */
  readonly dishForms = computed<ChartForm[]>(() => ['stacked', 'side-by-side', ...(fitsPie(this.line().length) ? ['share' as const] : [])]);
  readonly dishForm = computed(() => this.choices.form('today-dishes', this.dishForms()));
  readonly windowForm = computed(() => this.choices.form('today-windows', WINDOW_FORMS));

  /**
   * Every portion cooked, as picked up, to collect, no-show and left: one bar (the default), or a donut with the
   * portions cooked in its hole, or a pie, the parts in that fixed order.
   */
  readonly splitSpec = computed<ChartSpec>(() => {
    // Read only while the report shows; before it, every part is 0.
    const today = this.report();
    const parts = [
      { name: MANAGE_WORDS.pickedUp, value: today?.pickedUp ?? 0, tone: 'ok' as const },
      { name: MANAGE_WORDS.toCollect, value: today?.toCollect ?? 0, tone: 'series-1' as const },
      { name: MANAGE_WORDS.noShow, value: today?.noShow ?? 0, tone: 'danger' as const },
      { name: MANAGE_WORDS.left, value: Math.max(0, (today?.portionsTotal ?? 0) - (today?.portionsOrdered ?? 0)), tone: 'series-2' as const }
    ];
    const theme = this.themes.theme();
    const form = this.splitForm();
    if (form !== 'bar') {
      return pieChart({
        title: SPLIT_TITLE, theme, donut: form === 'donut', totalLabel: MANAGE_WORDS.cookedLower,
        parts: parts.map(part => ({ label: part.name, value: part.value, tone: part.tone }))
      });
    }
    const spec = stackedBar({
      title: SPLIT_TITLE,
      categories: [MANAGE_WORDS.cooked],
      series: parts.map(part => ({ name: part.name, values: [part.value], tone: part.tone })),
      theme
    });
    return { ...spec, height: '5rem' };
  });
  /**
   * The dishes in serving-line order, a sold-out dish saying so in its label: each as one bar of ordered and left (the
   * default), the two side by side, or a donut of each dish's share of the portions ordered.
   */
  readonly dishSpec = computed<ChartSpec>(() => {
    const line = this.line();
    const theme = this.themes.theme();
    const named = (dish: TodayDish) => (dish.portionsLeft <= 0 ? soldOutName(dish.name) : dish.name);
    const form = this.dishForm();
    if (form === 'share') {
      return pieChart({
        title: $localize`:@@today.shareOrdered:Share of the portions ordered`, theme, donut: true, totalLabel: MANAGE_WORDS.orderedLower,
        parts: line.map(dish => ({ label: dish.name, value: dish.portionsOrdered, ...(dish.portionsLeft <= 0 ? { note: MANAGE_WORDS.soldOutLower } : {}) }))
      });
    }
    const config = {
      title: MANAGE_WORDS.portionsPerDish,
      categories: line.map(named),
      series: [
        { name: MANAGE_WORDS.ordered, values: line.map(dish => dish.portionsOrdered), tone: 'series-1' as const },
        { name: MANAGE_WORDS.left, values: line.map(dish => Math.max(0, dish.portionsLeft)), tone: 'series-2' as const }
      ],
      theme
    };
    return form === 'side-by-side' ? groupedBars({ ...config, horizontal: true }) : stackedBar(config);
  });
  /** The windows in the chosen form, the window now marked in each. */
  readonly windowSpec = computed<ChartSpec>(() => windowChart(this.windowForm(), this.windows(), this.themes.theme(), this.nowWindow()));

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
    this.clock.load().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: settings => forkJoin([this.reports.getDaily(settings.today), this.menuItems.getAll()]).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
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
          this.error.set(problemMessage(error, $localize`:@@counter.loadFailed:Today’s orders could not be loaded. Try Refresh.`));
        }
      }),
      error: (error: unknown) => { done(); this.error.set(problemMessage(error, $localize`:@@counter.settingsFailed:The canteen settings could not be loaded. Try Refresh.`)); }
    });
  }
}
