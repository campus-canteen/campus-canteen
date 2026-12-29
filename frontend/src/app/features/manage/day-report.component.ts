import { Component, computed, inject, input, signal } from '@angular/core';
import { DailyReport, DailyReportDish, DailyReportSlot } from '../../core/models/api.models';
import { CsvColumn, csvFileName, csvTable } from '../../core/export/csv';
import { TakingsComponent } from './takings.component';
import { formatMenuDate, windowText } from '../../core/time/canteen-time';
import { ExportCsvComponent } from '../../shared/ui/export-csv.component';
import { SortHeaderComponent, SortState, TableComponent, TableFrameComponent, ariaSort, nextSort, sortRows } from '../../shared/ui/table.component';
import { ChartComponent } from '../../shared/ui/charts/chart.component';
import { ChartThemeStore } from '../../shared/ui/charts/chart-theme';
import { ChartSpec, SeriesData, fitsPie, groupedBars, percentBars, pieChart, stackedBar } from '../../shared/ui/charts/chart-options';
import { ChartChoiceComponent } from '../../shared/ui/charts/chart-choice.component';
import { KpiComponent } from '../../shared/ui/charts/kpi.component';
import { ChartChoiceStore, ChartForm } from '../../core/state/chart-choice.store';
import { WINDOW_FORMS, windowChart } from './window-chart';
import { MANAGE_WORDS } from './manage-words';

/** The dish table's number columns, in the order they show and export. */
const DISH_COLUMNS = [
  { key: 'portionsTotal', label: MANAGE_WORDS.cooked },
  { key: 'portionsLeft', label: MANAGE_WORDS.left },
  { key: 'portionsOrdered', label: MANAGE_WORDS.ordered },
  { key: 'toCollect', label: MANAGE_WORDS.toCollect },
  { key: 'pickedUp', label: MANAGE_WORDS.pickedUp },
  { key: 'noShow', label: MANAGE_WORDS.noShow },
  { key: 'turnedAway', label: MANAGE_WORDS.turnedAway }
] as const;

type DishNumber = (typeof DISH_COLUMNS)[number]['key'];
export type DishSortKey = 'name' | DishNumber;

const nameOf = (dish: DailyReportDish) => dish.name || MANAGE_WORDS.unnamedDish;
const windowOf = (slot: DailyReportSlot) => windowText(slot.start, slot.end);

const DISH_CSV: readonly CsvColumn<DailyReportDish>[] = [
  { header: MANAGE_WORDS.dish, value: nameOf },
  ...DISH_COLUMNS.map(column => ({ header: column.label, value: (dish: DailyReportDish) => dish[column.key] }))
];

const WINDOW_CSV: readonly CsvColumn<DailyReportSlot>[] = [
  { header: MANAGE_WORDS.window, value: windowOf },
  { header: MANAGE_WORDS.booked, value: slot => slot.booked },
  { header: MANAGE_WORDS.places, value: slot => slot.capacity }
];

/**
 * One day's report (UC-17) as the Reports page shows it (D51, step UI3): the day's totals as KPI tiles, then each dish
 * as a stacked bar of where its portions stand (picked up, to collect, no-show, left) with a sortable table of its seven
 * numbers (turned away sold out among them, R19, D47) at every width, then the pickup windows as columns of bookings
 * over places with their table. Each table exports what it shows as CSV. Dishes by name until a header is sorted (the
 * API promises no order), windows by start time. Each chart's form is the viewer's (D54, *Show as*); the tables and
 * exports stay whatever the form.
 */
@Component({
  selector: 'cc-day-report',
  imports: [KpiComponent, ChartComponent, ChartChoiceComponent, TableFrameComponent, TableComponent, SortHeaderComponent, ExportCsvComponent, TakingsComponent],
  template: `
    <h2 class="font-display text-section font-bold text-fg">{{ format(report().date) }}</h2>
    <ul class="cc-kpis mt-4 grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-5" aria-label="The day in numbers" i18n-aria-label="@@report.inNumbers">
      <li class="col-span-2 sm:col-span-1"><cc-kpi label="Ordered" i18n-label="@@manage.ordered" [value]="report().portionsOrdered" [of]="report().portionsTotal" /></li>
      <li><cc-kpi label="To collect" i18n-label="@@manage.toCollect" [value]="report().toCollect" /></li>
      <li><cc-kpi label="Picked up" i18n-label="@@manage.pickedUp" [value]="report().pickedUp" /></li>
      <li><cc-kpi label="No-show" i18n-label="@@manage.noShow" [value]="report().noShow" /></li>
      <li><cc-kpi label="Turned away" i18n-label="@@manage.turnedAway" [value]="report().turnedAway" /></li>
    </ul>

    <section class="mt-6 rounded-lg border border-rim bg-surface p-4 lg:p-5" aria-labelledby="report-takings-heading" data-report-takings>
      <cc-takings [takings]="report().takings" chartId="report-takings" headingId="report-takings-heading" [level]="3" what="report-takings" [from]="report().date" />
    </section>

    <section class="mt-6 rounded-lg border border-rim bg-surface p-4 lg:p-5" aria-labelledby="report-dishes-heading">
      <div class="flex flex-wrap items-center justify-between gap-x-4 gap-y-2">
        <h3 id="report-dishes-heading" class="font-display text-xl font-bold text-fg" i18n="@@nav.dishes">Dishes</h3>
        @if (dishes().length) { <cc-chart-choice chartId="report-dishes" [forms]="dishForms()" /> }
      </div>
      @if (dishes().length) {
        <p class="mt-1 text-sm text-fg-muted" i18n="@@report.dishesHint">Each dish’s portions cooked, by where they stand.</p>
        <cc-chart class="mt-4" [spec]="dishSpec()" />
        <cc-table-frame class="mt-4" label="Portions per dish" i18n-label="@@manage.portionsPerDish">
          <cc-export-csv ccTableToolbar class="ml-auto" [table]="dishCsv()" />
          <table ccTable [stickyFirst]="true" data-dishes>
            <thead>
              <tr>
                <th scope="col" [attr.aria-sort]="sortOf('name')"><button ccSortHeader [direction]="sortOf('name')" (sort)="sortBy('name')" i18n="@@dishes.dish">Dish</button></th>
                @for (column of columns; track column.key) {
                  <th scope="col" class="whitespace-nowrap text-right" [attr.aria-sort]="sortOf(column.key)">
                    <button ccSortHeader [direction]="sortOf(column.key)" (sort)="sortBy(column.key)">{{ column.label }}</button>
                  </th>
                }
              </tr>
            </thead>
            <tbody>
              @for (dish of sortedDishes(); track dish.menuItemId) {
                <tr>
                  <td class="min-w-[9rem]">{{ name(dish) }}</td>
                  @for (column of columns; track column.key) { <td class="cc-num">{{ dish[column.key] }}</td> }
                </tr>
              }
            </tbody>
          </table>
        </cc-table-frame>
      } @else {
        <p class="mt-2 text-sm text-fg-muted" i18n="@@report.noDishes">This menu has no dishes.</p>
      }
    </section>

    <section class="mt-6 rounded-lg border border-rim bg-surface p-4 lg:p-5" aria-labelledby="report-windows-heading">
      <div class="flex flex-wrap items-center justify-between gap-x-4 gap-y-2">
        <h3 id="report-windows-heading" class="font-display text-xl font-bold text-fg" i18n="@@manage.pickupWindows">Pickup windows</h3>
        @if (windows().length) { <cc-chart-choice chartId="report-windows" [forms]="windowForms" /> }
      </div>
      @if (windows().length) {
        <p class="mt-1 text-sm text-fg-muted" i18n="@@manage.windowsHint">Orders booked in each window, of its places.</p>
        <div class="mt-4 grid grid-cols-1 items-start gap-6 xl:grid-cols-[minmax(0,3fr)_minmax(0,2fr)]">
          <cc-chart [spec]="windowSpec()" />
          <!-- A day has up to 12 windows: the frame stops at about 7 rows and scrolls, its header in view. -->
          <cc-table-frame label="Pickup windows" i18n-label="@@manage.pickupWindows" maxHeight="20rem">
            <cc-export-csv ccTableToolbar class="ml-auto" [table]="windowCsv()" />
            <table ccTable data-windows>
              <thead><tr><th scope="col" i18n="@@manage.window">Window</th><th scope="col" class="text-right" i18n="@@manage.booked">Booked</th><th scope="col" class="text-right" i18n="@@chart.places">Places</th></tr></thead>
              <tbody>
                @for (window of windows(); track window.start) {
                  <tr>
                    <td class="whitespace-nowrap font-display">{{ windowLabel(window) }}</td>
                    <td class="cc-num">@if (window.booked >= window.capacity) { <ng-container i18n="@@manage.fullBooked">Full, {{ window.booked }}</ng-container> } @else { {{ window.booked }} }</td>
                    <td class="cc-num">{{ window.capacity }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </cc-table-frame>
        </div>
      } @else {
        <p class="mt-2 text-sm text-fg-muted" i18n="@@report.noWindows">This menu has no pickup windows.</p>
      }
    </section>
  `,
  host: { class: 'block' }
})
export class DayReportComponent {
  readonly report = input.required<DailyReport>();
  private readonly themes = inject(ChartThemeStore);
  private readonly choices = inject(ChartChoiceStore);
  protected readonly format = formatMenuDate;
  protected readonly columns = DISH_COLUMNS;
  protected readonly windowForms = WINDOW_FORMS;
  protected readonly name = nameOf;
  protected readonly windowLabel = windowOf;

  /** The table's order: none (by name) until the manager sorts a column. */
  readonly sort = signal<SortState<DishSortKey> | null>(null);

  /** The dishes by name (the API promises no order); the chart keeps this order whatever the table's. */
  readonly dishes = computed(() => sortRows(this.report().dishes, nameOf, 'ascending'));
  readonly sortedDishes = computed(() => {
    const sort = this.sort();
    if (!sort) return this.dishes();
    return sortRows(this.dishes(), dish => (sort.key === 'name' ? nameOf(dish) : dish[sort.key]), sort.direction);
  });
  /** The windows by start time (the API returns them so; sorted again, rule 6). */
  readonly windows = computed(() => [...this.report().slots].sort((a, b) => a.start.localeCompare(b.start)));

  /** *Share* only with 2 to 8 dishes (D54); the form shown is the viewer's when offered, else the default. */
  readonly dishForms = computed<ChartForm[]>(() => ['stacked', 'side-by-side', 'percent', ...(fitsPie(this.dishes().length) ? ['share' as const] : [])]);
  readonly dishForm = computed(() => this.choices.form('report-dishes', this.dishForms()));
  readonly windowForm = computed(() => this.choices.form('report-windows', WINDOW_FORMS));

  /**
   * The dishes by name, their portions cooked as picked up, to collect, no-show and left: one stacked bar each (the
   * default), the parts side by side, each bar as 100 % of its own portions, or a donut of each dish's share of the
   * portions cooked.
   */
  readonly dishSpec = computed<ChartSpec>(() => {
    const dishes = this.dishes();
    const theme = this.themes.theme();
    const form = this.dishForm();
    if (form === 'share') {
      return pieChart({
        title: $localize`:@@report.shareCooked:Share of the portions cooked`, theme, donut: true, totalLabel: MANAGE_WORDS.cookedLower,
        parts: dishes.map(dish => ({ label: nameOf(dish), value: dish.portionsTotal }))
      });
    }
    const series: SeriesData[] = [
      { name: MANAGE_WORDS.pickedUp, values: dishes.map(dish => dish.pickedUp), tone: 'ok' },
      { name: MANAGE_WORDS.toCollect, values: dishes.map(dish => dish.toCollect), tone: 'series-1' },
      { name: MANAGE_WORDS.noShow, values: dishes.map(dish => dish.noShow), tone: 'danger' },
      { name: MANAGE_WORDS.left, values: dishes.map(dish => Math.max(0, dish.portionsLeft)), tone: 'series-2' }
    ];
    const config = { title: MANAGE_WORDS.portionsPerDish, categories: dishes.map(nameOf), series, theme };
    if (form === 'side-by-side') return groupedBars({ ...config, horizontal: true });
    return form === 'percent' ? percentBars(config) : stackedBar(config);
  });
  /** The windows in the chosen form (no window is now on a report). */
  readonly windowSpec = computed<ChartSpec>(() => windowChart(this.windowForm(), this.windows(), this.themes.theme()));

  /** What each table shows, in its order, ready for *Export CSV*. */
  readonly dishCsv = computed(() => csvTable(csvFileName('report-dishes', this.report().date), DISH_CSV, this.sortedDishes()));
  readonly windowCsv = computed(() => csvTable(csvFileName('report-windows', this.report().date), WINDOW_CSV, this.windows()));

  sortOf(key: DishSortKey) {
    return ariaSort(this.sort(), key);
  }

  sortBy(key: DishSortKey): void {
    this.sort.update(state => nextSort(state, key));
  }
}
