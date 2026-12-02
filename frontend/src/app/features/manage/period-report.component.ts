import { Component, computed, inject, input } from '@angular/core';
import { PeriodReport, PeriodReportDay, PeriodReportDish } from '../../core/models/api.models';
import { CsvColumn, csvFileName, csvTable } from '../../core/export/csv';
import { formatMenuDate } from '../../core/time/canteen-time';
import { ExportCsvComponent } from '../../shared/ui/export-csv.component';
import { TableComponent, TableFrameComponent, sortRows } from '../../shared/ui/table.component';
import { ChartComponent } from '../../shared/ui/charts/chart.component';
import { ChartThemeStore } from '../../shared/ui/charts/chart-theme';
import { ChartSpec, SeriesData, groupedBars, lineChart } from '../../shared/ui/charts/chart-options';
import { ChartChoiceComponent } from '../../shared/ui/charts/chart-choice.component';
import { KpiComponent } from '../../shared/ui/charts/kpi.component';
import { ChartChoiceStore, ChartForm } from '../../core/state/chart-choice.store';

/** The most days a period's chart draws as columns (D54): past it, three columns a day are too thin to read. */
export const PERIOD_COLUMNS_MAX_DAYS = 14;

const UNNAMED = 'Unnamed dish';

/** The number columns both tables share, in the order they show and export. */
const NUMBER_COLUMNS = [
  { key: 'cooked', label: 'Cooked' },
  { key: 'ordered', label: 'Ordered' },
  { key: 'pickedUp', label: 'Picked up' },
  { key: 'noShow', label: 'No-show' },
  { key: 'turnedAway', label: 'Turned away' }
] as const;

const nameOf = (dish: PeriodReportDish) => dish.name || UNNAMED;

const DAY_CSV: readonly CsvColumn<PeriodReportDay>[] = [
  { header: 'Date', value: day => day.date },
  ...NUMBER_COLUMNS.map(column => ({ header: column.label, value: (day: PeriodReportDay) => day[column.key] }))
];

const DISH_CSV: readonly CsvColumn<PeriodReportDish>[] = [
  { header: 'Dish', value: nameOf },
  { header: 'Category', value: dish => dish.category ?? '' },
  { header: 'Days on menu', value: dish => dish.daysOnMenu },
  ...NUMBER_COLUMNS.map(column => ({ header: column.label, value: (dish: PeriodReportDish) => dish[column.key] }))
];

/**
 * A period's report (route 30, Sprint 6 item 4, step RP2) as the Reports page shows it: the totals as KPI tiles, the
 * days with a menu as a line chart of portions cooked, ordered and picked up with a table of every number, then each
 * dish's totals over the period as a table. Both tables export what they show as CSV, named after the period. Days
 * oldest first and dishes by name (the API returns them so; sorted again, angular-frontend rule 6). The days' chart is
 * lines or, up to PERIOD_COLUMNS_MAX_DAYS days, columns, as the viewer picks (D54, *Show as*).
 */
@Component({
  selector: 'cc-period-report',
  imports: [KpiComponent, ChartComponent, ChartChoiceComponent, TableFrameComponent, TableComponent, ExportCsvComponent],
  template: `
    <h2 class="font-display text-2xl font-bold text-fg">{{ format(report().from) }} to {{ format(report().to) }}</h2>
    @if (days().length) {
      <ul class="mt-4 grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-6" aria-label="The period in numbers">
        <li><cc-kpi label="Days with a menu" [value]="totals().daysWithMenu" /></li>
        <li><cc-kpi label="Cooked" [value]="totals().cooked" /></li>
        <li><cc-kpi label="Ordered" [value]="totals().ordered" [of]="totals().cooked" [trend]="orderedTrend()" /></li>
        <li><cc-kpi label="Picked up" [value]="totals().pickedUp" /></li>
        <li><cc-kpi label="No-show" [value]="totals().noShow" /></li>
        <li><cc-kpi label="Turned away" [value]="totals().turnedAway" /></li>
      </ul>
      <p class="mt-3 text-sm text-fg-muted" data-no-show-rate>{{ noShowSentence() }}</p>

      <section class="mt-8 rounded-lg border border-rim bg-surface p-4 md:p-6" aria-labelledby="period-days-heading">
        <div class="flex flex-wrap items-center justify-between gap-x-4 gap-y-2">
          <h3 id="period-days-heading" class="font-display text-xl font-bold text-fg">Days</h3>
          <cc-chart-choice chartId="period-days" [forms]="dayForms()" />
        </div>
        <p class="mt-1 text-sm text-fg-muted">Portions cooked, ordered and picked up on each day with a menu.</p>
        <cc-chart class="mt-4" [spec]="daySpec()" />
        <cc-table-frame class="mt-4" label="Portions per day" maxHeight="24rem">
          <cc-export-csv ccTableToolbar class="ml-auto" [table]="dayCsv()" />
          <table ccTable [stickyFirst]="true" data-days>
            <thead>
              <tr>
                <th scope="col">Date</th>
                @for (column of columns; track column.key) { <th scope="col" class="whitespace-nowrap text-right">{{ column.label }}</th> }
              </tr>
            </thead>
            <tbody>
              @for (day of days(); track day.date) {
                <tr>
                  <td class="whitespace-nowrap font-display">{{ format(day.date) }}</td>
                  @for (column of columns; track column.key) { <td class="cc-num">{{ day[column.key] }}</td> }
                </tr>
              }
            </tbody>
          </table>
        </cc-table-frame>
      </section>

      <section class="mt-8 rounded-lg border border-rim bg-surface p-4 md:p-6" aria-labelledby="period-dishes-heading">
        <h3 id="period-dishes-heading" class="font-display text-xl font-bold text-fg">Dishes</h3>
        <p class="mt-1 text-sm text-fg-muted">Each dish’s portions over the period, on the days it was on the menu.</p>
        <cc-table-frame class="mt-4" label="Portions per dish over the period">
          <cc-export-csv ccTableToolbar class="ml-auto" [table]="dishCsv()" />
          <table ccTable [stickyFirst]="true" data-period-dishes>
            <thead>
              <tr>
                <th scope="col">Dish</th>
                <th scope="col">Category</th>
                <th scope="col" class="whitespace-nowrap text-right">Days on menu</th>
                @for (column of columns; track column.key) { <th scope="col" class="whitespace-nowrap text-right">{{ column.label }}</th> }
              </tr>
            </thead>
            <tbody>
              @for (dish of dishes(); track dish.menuItemId) {
                <tr>
                  <td class="min-w-[9rem]">{{ name(dish) }}</td>
                  <td class="whitespace-nowrap">{{ dish.category ?? '' }}</td>
                  <td class="cc-num">{{ dish.daysOnMenu }}</td>
                  @for (column of columns; track column.key) { <td class="cc-num">{{ dish[column.key] }}</td> }
                </tr>
              }
            </tbody>
          </table>
        </cc-table-frame>
      </section>
    } @else {
      <div class="mt-4 rounded-lg border border-dashed border-rim-strong bg-surface p-8" data-empty-period>
        <p class="font-display text-xl font-bold text-fg">No menu was published in this period.</p>
        <p class="mt-1 text-sm text-fg-muted">A period report adds up the days with a menu. Pick other dates.</p>
      </div>
    }
  `,
  host: { class: 'block' }
})
export class PeriodReportComponent {
  readonly report = input.required<PeriodReport>();
  private readonly themes = inject(ChartThemeStore);
  private readonly choices = inject(ChartChoiceStore);
  protected readonly format = formatMenuDate;
  protected readonly columns = NUMBER_COLUMNS;
  protected readonly name = nameOf;

  readonly totals = computed(() => this.report().totals);
  readonly days = computed(() => [...this.report().days].sort((a, b) => a.date.localeCompare(b.date)));
  readonly dishes = computed(() => sortRows(this.report().dishes, nameOf, 'ascending'));
  readonly orderedTrend = computed(() => this.days().map(day => day.ordered));

  /** The no-show rate the API computed, in words (a share of the orders picked up or missed). */
  readonly noShowSentence = computed(() => {
    const { pickedUp, noShow, noShowRate } = this.totals();
    if (pickedUp + noShow === 0) return 'No order was picked up or missed in this period yet.';
    const percent = Math.round(noShowRate * 1000) / 10;
    return `${percent} % of the portions picked up or missed were no-shows.`;
  });

  /** *Columns* only up to PERIOD_COLUMNS_MAX_DAYS days with a menu; the form shown is the viewer's when offered. */
  readonly dayForms = computed<ChartForm[]>(() => ['lines', ...(this.days().length <= PERIOD_COLUMNS_MAX_DAYS ? ['columns' as const] : [])]);
  readonly dayForm = computed(() => this.choices.form('period-days', this.dayForms()));

  /** The days with a menu: portions cooked (dashed, the reference), ordered and picked up, as lines or columns. */
  readonly daySpec = computed<ChartSpec>(() => {
    const days = this.days();
    const categories = days.map(day => formatMenuDate(day.date));
    const theme = this.themes.theme();
    const series: (SeriesData & { dashed?: boolean })[] = [
      { name: 'Cooked', values: days.map(day => day.cooked), tone: 'reference', dashed: true },
      { name: 'Ordered', values: days.map(day => day.ordered), tone: 'series-1' },
      { name: 'Picked up', values: days.map(day => day.pickedUp), tone: 'ok' }
    ];
    return this.dayForm() === 'columns'
      ? groupedBars({ title: 'Portions per day', categories, series, theme })
      : lineChart({ title: 'Portions per day', categories, series, theme });
  });

  readonly dayCsv = computed(() => csvTable(csvFileName('period-days', this.report().from, this.report().to), DAY_CSV, this.days()));
  readonly dishCsv = computed(() => csvTable(csvFileName('period-dishes', this.report().from, this.report().to), DISH_CSV, this.dishes()));
}
