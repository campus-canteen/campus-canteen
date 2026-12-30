import { formatNumber } from '@angular/common';
import { Component, LOCALE_ID, computed, inject, input } from '@angular/core';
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
import { categoryLabel } from '../../shared/ui/food';
import { MANAGE_WORDS, dateSpan } from './manage-words';
import { LikedComponent } from './liked.component';
import { TAKINGS_WORDS, TakingsComponent } from './takings.component';
import { formatRon } from '../../shared/ui/ron.pipe';

/** The most days a period's chart draws as columns (D54): past it, three columns a day are too thin to read. */
export const PERIOD_COLUMNS_MAX_DAYS = 14;

/** The number columns both tables share, in the order they show and export. */
const NUMBER_COLUMNS = [
  { key: 'cooked', label: MANAGE_WORDS.cooked },
  { key: 'ordered', label: MANAGE_WORDS.ordered },
  { key: 'pickedUp', label: MANAGE_WORDS.pickedUp },
  { key: 'noShow', label: MANAGE_WORDS.noShow },
  { key: 'turnedAway', label: MANAGE_WORDS.turnedAway },
  { key: 'leftover', label: MANAGE_WORDS.leftover },
  { key: 'wasted', label: MANAGE_WORDS.wasted }
] as const;

const nameOf = (dish: PeriodReportDish) => dish.name || MANAGE_WORDS.unnamedDish;

const DAYS_ON_MENU = $localize`:@@period.daysOnMenu:Days on menu`;
const THUMBS_UP = $localize`:@@period.thumbsUp:Thumbs up`;
const RATINGS = $localize`:@@period.ratings:Ratings`;
const PORTIONS_PER_DAY = $localize`:@@period.portionsPerDay:Portions per day`;

/** Each day's money (D66), after its portions, in the days' table and export. */
const MONEY_COLUMNS = [
  { key: 'takenWallet', label: TAKINGS_WORDS.fromWallets },
  { key: 'takenCounter', label: TAKINGS_WORDS.atCounter },
  { key: 'refunded', label: TAKINGS_WORDS.refunded },
  { key: 'keptFromNoShows', label: TAKINGS_WORDS.keptFromNoShows }
] as const;

/** A money column's header in the export, with its unit: "From wallets (RON)". */
const inRon = (label: string) => $localize`:@@takings.inRon:${label}:label: (RON)`;

const DAY_CSV: readonly CsvColumn<PeriodReportDay>[] = [
  { header: MANAGE_WORDS.date, value: day => day.date },
  ...NUMBER_COLUMNS.map(column => ({ header: column.label, value: (day: PeriodReportDay) => day[column.key] })),
  { header: inRon(MANAGE_WORDS.noShowValue), value: day => day.noShowValue },
  ...MONEY_COLUMNS.map(column => ({ header: inRon(column.label), value: (day: PeriodReportDay) => day.takings[column.key] }))
];

const DISH_CSV: readonly CsvColumn<PeriodReportDish>[] = [
  { header: MANAGE_WORDS.dish, value: nameOf },
  { header: $localize`:@@dishes.category:Category`, value: dish => dish.category ?? '' },
  { header: DAYS_ON_MENU, value: dish => dish.daysOnMenu },
  ...NUMBER_COLUMNS.map(column => ({ header: column.label, value: (dish: PeriodReportDish) => dish[column.key] })),
  { header: inRon(MANAGE_WORDS.noShowValue), value: dish => dish.noShowValue },
  // R31 (D65): the counts, so a spreadsheet can make its own share; 0 ratings is a dish nobody rated.
  { header: THUMBS_UP, value: dish => dish.thumbsUp },
  { header: RATINGS, value: dish => dish.ratings }
];

/**
 * A period's report (route 30, Sprint 6 item 4, step RP2) as the Reports page shows it: the totals as KPI tiles, the
 * days with a menu as a line chart of portions cooked, ordered and picked up with a table of every number, then each
 * dish's totals over the period as a table. Both tables export what they show as CSV, named after the period. Days
 * oldest first and dishes by name (the API returns them so; sorted again, angular-frontend rule 6). The days' chart is
 * lines or, up to PERIOD_COLUMNS_MAX_DAYS days, columns, as the viewer picks (D54, *Show as*). The dishes' table ends
 * with *Liked* (R31, D65): the API's share of thumbs up with the number of ratings beside it, so a 100 % from one rating
 * reads as such, and a dash for a dish nobody rated. The period's takings (D66) come after the tiles (`cc-takings`),
 * and each day's money closes its row of the days' table and export.
 */
@Component({
  selector: 'cc-period-report',
  imports: [KpiComponent, ChartComponent, ChartChoiceComponent, TableFrameComponent, TableComponent, ExportCsvComponent, LikedComponent, TakingsComponent],
  template: `
    <h2 class="font-display text-section font-bold text-fg">{{ span() }}</h2>
    @if (days().length) {
      <ul class="cc-kpis mt-4 grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-4 xl:grid-cols-7" aria-label="The period in numbers" i18n-aria-label="@@period.inNumbers">
        <li><cc-kpi label="Days with a menu" i18n-label="@@period.daysWithMenu" [value]="totals().daysWithMenu" /></li>
        <li><cc-kpi label="Cooked" i18n-label="@@manage.cooked" [value]="totals().cooked" /></li>
        <li><cc-kpi label="Ordered" i18n-label="@@manage.ordered" [value]="totals().ordered" [of]="totals().cooked" [trend]="orderedTrend()" /></li>
        <li><cc-kpi label="Picked up" i18n-label="@@manage.pickedUp" [value]="totals().pickedUp" /></li>
        <li><cc-kpi label="No-show" i18n-label="@@manage.noShow" [value]="totals().noShow" /></li>
        <li><cc-kpi label="Turned away" i18n-label="@@manage.turnedAway" [value]="totals().turnedAway" /></li>
        <li><cc-kpi label="Wasted" i18n-label="@@manage.wasted" [value]="totals().wasted" [of]="totals().cooked" /></li>
      </ul>
      <p class="mt-3 text-sm text-fg-muted" data-no-show-rate>{{ noShowSentence() }}</p>
      <p class="mt-1 text-sm text-fg-muted" data-waste-rate>{{ wasteSentence() }}</p>

      <section class="mt-6 rounded-lg border border-rim bg-surface p-4 lg:p-5" aria-labelledby="period-takings-heading" data-period-takings>
        <cc-takings [takings]="totals().takings" chartId="period-takings" headingId="period-takings-heading" [level]="3" what="period-takings" [from]="report().from" [to]="report().to" />
      </section>

      <section class="mt-6 rounded-lg border border-rim bg-surface p-4 lg:p-5" aria-labelledby="period-days-heading">
        <div class="flex flex-wrap items-center justify-between gap-x-4 gap-y-2">
          <h3 id="period-days-heading" class="mr-auto font-display text-xl font-bold text-fg" i18n="@@period.days">Days</h3>
          <cc-chart-choice chartId="period-days" [forms]="dayForms()" /><cc-export-csv [table]="dayCsv()" />
        </div>
        <p class="mt-1 text-sm text-fg-muted" i18n="@@period.daysHint">Portions cooked, ordered and picked up on each day with a menu.</p>
        <cc-chart class="mt-4" [spec]="daySpec()" />
        <cc-table-frame class="mt-4" label="Portions per day" i18n-label="@@period.portionsPerDay" maxHeight="24rem">
          <table ccTable [stickyFirst]="true" data-days>
            <thead>
              <tr>
                <th scope="col" i18n="@@menus.csv.date">Date</th>
                @for (column of columns; track column.key) { <th scope="col" class="whitespace-nowrap text-right">{{ column.label }}</th> }
                <th scope="col" class="whitespace-nowrap text-right" i18n="@@manage.noShowValue">No-show value</th>
                @for (column of moneyColumns; track column.key) { <th scope="col" class="whitespace-nowrap text-right">{{ column.label }}</th> }
              </tr>
            </thead>
            <tbody>
              @for (day of days(); track day.date) {
                <tr>
                  <td class="whitespace-nowrap font-display">{{ format(day.date) }}</td>
                  @for (column of columns; track column.key) { <td class="cc-num">{{ day[column.key] }}</td> }
                  <td class="cc-num whitespace-nowrap" data-no-show-value>{{ ron(day.noShowValue) }}</td>
                  @for (column of moneyColumns; track column.key) { <td class="cc-num whitespace-nowrap" [attr.data-money]="column.key">{{ ron(day.takings[column.key]) }}</td> }
                </tr>
              }
            </tbody>
          </table>
        </cc-table-frame>
      </section>

      <section class="mt-6 rounded-lg border border-rim bg-surface p-4 lg:p-5" aria-labelledby="period-dishes-heading">
        <div class="flex flex-wrap items-center justify-between gap-x-4 gap-y-2">
          <h3 id="period-dishes-heading" class="font-display text-xl font-bold text-fg" i18n="@@nav.dishes">Dishes</h3>
          <cc-export-csv [table]="dishCsv()" />
        </div>
        <p class="mt-1 text-sm text-fg-muted" i18n="@@period.dishesHint">Each dish’s portions over the period, on the days it was on the menu.</p>
        <cc-table-frame class="mt-4" label="Portions per dish over the period" i18n-label="@@period.dishTable">
          <table ccTable [stickyFirst]="true" data-period-dishes>
            <thead>
              <tr>
                <th scope="col" i18n="@@dishes.dish">Dish</th>
                <th scope="col" i18n="@@dishes.category">Category</th>
                <th scope="col" class="whitespace-nowrap text-right" i18n="@@period.daysOnMenu">Days on menu</th>
                @for (column of columns; track column.key) { <th scope="col" class="whitespace-nowrap text-right">{{ column.label }}</th> }
                <th scope="col" class="whitespace-nowrap text-right" i18n="@@manage.noShowValue">No-show value</th>
                <th scope="col" class="whitespace-nowrap text-right" i18n="@@period.liked">Liked</th>
              </tr>
            </thead>
            <tbody>
              @for (dish of dishes(); track dish.menuItemId) {
                <tr>
                  <td class="min-w-[9rem]">{{ name(dish) }}</td>
                  <td class="whitespace-nowrap">{{ categoryLabel(dish.category ?? '') }}</td>
                  <td class="cc-num">{{ dish.daysOnMenu }}</td>
                  @for (column of columns; track column.key) { <td class="cc-num">{{ dish[column.key] }}</td> }
                  <td class="cc-num whitespace-nowrap" data-no-show-value>{{ ron(dish.noShowValue) }}</td>
                  <td class="cc-num whitespace-nowrap" data-liked><cc-liked [share]="dish.likedShare" [ratings]="dish.ratings" /></td>
                </tr>
              }
            </tbody>
          </table>
        </cc-table-frame>
      </section>
    } @else {
      <div class="mt-4 rounded-lg border border-dashed border-rim-strong bg-surface p-8" data-empty-period>
        <p class="font-display text-xl font-bold text-fg" i18n="@@period.empty">No menu was published in this period.</p>
        <p class="mt-1 text-sm text-fg-muted" i18n="@@period.emptyHint">A period report adds up the days with a menu. Pick other dates.</p>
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
  protected readonly moneyColumns = MONEY_COLUMNS;
  protected readonly name = nameOf;
  protected readonly categoryLabel = categoryLabel;
  private readonly locale = inject(LOCALE_ID);

  readonly span = computed(() => dateSpan(formatMenuDate(this.report().from), formatMenuDate(this.report().to)));

  readonly totals = computed(() => this.report().totals);
  readonly days = computed(() => [...this.report().days].sort((a, b) => a.date.localeCompare(b.date)));
  readonly dishes = computed(() => sortRows(this.report().dishes, nameOf, 'ascending'));
  readonly orderedTrend = computed(() => this.days().map(day => day.ordered));

  /** The no-show rate the API computed, in words (a share of the orders picked up or missed). */
  readonly noShowSentence = computed(() => {
    const { pickedUp, noShow, noShowRate } = this.totals();
    if (pickedUp + noShow === 0) return $localize`:@@period.noShowNone:No order was picked up or missed in this period yet.`;
    const percent = formatNumber(Math.round(noShowRate * 1000) / 10, this.locale, '1.0-1');
    return $localize`:@@period.noShowRate:${percent}:percent:\u00a0% of the portions picked up or missed were no-shows.`;
  });

  /**
   * The waste (Sprint 9 item 2) in words: the API's waste rate, then its two parts and what the no-shows were ordered at.
   * A day with a menu always cooked something, so there is no sentence for nothing cooked.
   */
  readonly wasteSentence = computed(() => {
    const { wasteRate, leftover, noShow, noShowValue } = this.totals();
    const percent = formatNumber(Math.round(wasteRate * 1000) / 10, this.locale, '1.0-1');
    const value = formatRon(noShowValue, this.locale);
    return $localize`:@@period.wasteRate:${percent}:percent:\u00a0% of the portions cooked were wasted (${leftover}:leftover: left over, ${noShow}:noShow: not collected). The no-shows were ordered at ${value}:value:.`;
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
      { name: MANAGE_WORDS.cooked, values: days.map(day => day.cooked), tone: 'reference', dashed: true },
      { name: MANAGE_WORDS.ordered, values: days.map(day => day.ordered), tone: 'series-1' },
      { name: MANAGE_WORDS.pickedUp, values: days.map(day => day.pickedUp), tone: 'ok' }
    ];
    return this.dayForm() === 'columns'
      ? groupedBars({ title: PORTIONS_PER_DAY, categories, series, theme })
      : lineChart({ title: PORTIONS_PER_DAY, categories, series, theme });
  });

  ron(amount: number): string {
    return formatRon(amount, this.locale);
  }

  readonly dayCsv = computed(() => csvTable(csvFileName('period-days', this.report().from, this.report().to), DAY_CSV, this.days()));
  readonly dishCsv = computed(() => csvTable(csvFileName('period-dishes', this.report().from, this.report().to), DISH_CSV, this.dishes()));
}
