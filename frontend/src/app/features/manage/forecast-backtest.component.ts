import { formatNumber } from '@angular/common';
import { Component, LOCALE_ID, computed, inject, input } from '@angular/core';
import { BacktestError, BacktestWeek, ForecastBacktest } from '../../core/models/api.models';
import { CsvColumn, csvFileName, csvTable } from '../../core/export/csv';
import { formatMenuDate } from '../../core/time/canteen-time';
import { ExportCsvComponent } from '../../shared/ui/export-csv.component';
import { TableComponent, TableFrameComponent } from '../../shared/ui/table.component';
import { ChartComponent } from '../../shared/ui/charts/chart.component';
import { ChartThemeStore } from '../../shared/ui/charts/chart-theme';
import { ChartSpec, SeriesData, SeriesTone, groupedBars, lineChart } from '../../shared/ui/charts/chart-options';
import { ChartChoiceStore, ChartForm } from '../../core/state/chart-choice.store';
import { KpiComponent } from '../../shared/ui/charts/kpi.component';
import { BASELINE_MODEL, forecasterLabel } from './forecast-labels';
import { oneDecimal } from './forecast-accuracy.component';
import { dateSpan } from './manage-words';

/** The forms of the backtest chart (D54): lines first, the default; *Show as* sits in the page's section heading. */
export const BACKTEST_FORMS: readonly ChartForm[] = ['lines', 'columns'];

/** The backtest's own words, shared by the table, its export and the chart. */
const WORDS = {
  weekOf: $localize`:@@backtest.weekOf:Week of`,
  days: $localize`:@@backtest.days:Days`,
  chart: $localize`:@@backtest.chart:Portions a day each forecaster missed by, week by week`
};

/**
 * The lines' tones: the baseline the dashed reference (D44), the others the two series hues in the API's order (the
 * served one first), then the same hues dashed (only the test forecaster makes a third, `Ai:Provider = Fake`).
 */
const TONES: readonly { tone: SeriesTone; dashed: boolean }[] = [
  { tone: 'series-1', dashed: false },
  { tone: 'series-2', dashed: false },
  { tone: 'series-1', dashed: true },
  { tone: 'series-2', dashed: true }
];

/** A model's error in one week, by the order the API gives each week's errors in (the models' order). */
const errorOf = (week: BacktestWeek, model: string) => week.errors.find(error => error.model === model)?.mae ?? 0;

/**
 * The forecasters compared on the past weeks (route 69, Sprint 9 item 3, D73) as the Forecast page shows them: each
 * one's error over the weeks as KPI tiles, which one missed least and which is served in words, the weekly errors as
 * lines or columns, and each week as a table that exports as CSV. The served forecaster changes only when Evaluate shows
 * another beats the baseline (D73), so the page says so when another missed least here. Display only (R10).
 */
@Component({
  selector: 'cc-forecast-backtest',
  imports: [KpiComponent, ChartComponent, TableFrameComponent, TableComponent, ExportCsvComponent],
  template: `
    <ul class="cc-kpis mt-4 grid sm:grid-cols-2 lg:grid-cols-3" aria-label="Each forecaster's error in portions a day" i18n-aria-label="@@backtest.inNumbers">
      @for (model of models(); track model.model) {
        <li data-backtest-model [attr.data-served]="model.model === backtest().served ? '' : null">
          <cc-kpi [label]="label(model.model)" [value]="round(model.mae)" />
        </li>
      }
    </ul>
    <p class="mt-4 max-w-[65ch] text-sm text-fg" data-backtest-summary>{{ sentence() }}</p>
    <div class="mt-4 flex flex-wrap items-end justify-between gap-4">
    <dl class="grid grow gap-x-8 gap-y-3 text-sm sm:grid-cols-2">
      <div><dt class="text-fg-muted" i18n="@@backtest.served">Served now</dt><dd class="mt-0.5 font-semibold text-fg" data-backtest-served>{{ served() }}</dd></div>
      <div><dt class="text-fg-muted" i18n="@@backtest.weeksChecked">Weeks compared</dt><dd class="mt-0.5 text-fg">{{ span() }}</dd></div>
    </dl>
    <cc-export-csv [table]="weekCsv()" />
    </div>
    <cc-chart class="mt-6" [spec]="chartSpec()" />
    <cc-table-frame class="mt-6" label="Each forecaster's error per week" i18n-label="@@backtest.table">
      <table ccTable [stickyFirst]="true" data-backtest-weeks>
        <thead>
          <tr>
            <th scope="col" class="whitespace-nowrap" i18n="@@backtest.weekOf">Week of</th>
            <th scope="col" class="text-right" i18n="@@backtest.days">Days</th>
            @for (model of models(); track model.model) {
              <th scope="col" class="text-right">{{ label(model.model) }}</th>
            }
          </tr>
        </thead>
        <tbody>
          @for (week of weeks(); track week.weekOf) {
            <tr>
              <td class="whitespace-nowrap font-display">{{ format(week.weekOf) }}</td>
              <td class="cc-num">{{ week.days }}</td>
              @for (model of models(); track model.model) {
                <td class="cc-num">{{ decimal(errorOf(week, model.model)) }}</td>
              }
            </tr>
          }
        </tbody>
      </table>
    </cc-table-frame>
    <p class="mt-2 text-sm text-fg-muted" i18n="@@backtest.hint">Each number is how many portions a day a forecaster missed by on average that week; lower is better.</p>
  `,
  host: { class: 'block' }
})
export class ForecastBacktestComponent {
  /** Never empty: the API answers `Forecast.NotEnoughHistory` instead of a week-less backtest. */
  readonly backtest = input.required<ForecastBacktest>();
  private readonly themes = inject(ChartThemeStore);
  private readonly choices = inject(ChartChoiceStore);
  private readonly locale = inject(LOCALE_ID);
  protected readonly format = formatMenuDate;
  protected readonly label = forecasterLabel;
  protected readonly round = oneDecimal;
  protected readonly errorOf = errorOf;

  /** In the API's order: the served one first (D73). */
  readonly models = computed(() => this.backtest().models);
  /** Oldest first (the API returns them so; sorted again, angular-frontend rule 6). */
  readonly weeks = computed(() => [...this.backtest().weeks].sort((a, b) => a.weekOf.localeCompare(b.weekOf)));
  readonly served = computed(() => forecasterLabel(this.backtest().served));
  /** From the first week's Monday to the last week's. */
  readonly span = computed(() => {
    const weeks = this.weeks();
    return dateSpan(formatMenuDate(weeks[0].weekOf), formatMenuDate(weeks[weeks.length - 1].weekOf));
  });

  /** The model that missed least; the first of a tie, so the served one wins a tie (it is first). */
  readonly best = computed(() => this.models().reduce<BacktestError | null>((best, model) => (!best || model.mae < best.mae ? model : best), null));

  /**
   * Which one missed least, as a whole sentence: the served one, or another, which these weeks alone never make served
   * (D73: Evaluate's 20 weeks decide).
   */
  readonly sentence = computed(() => {
    const best = this.best();
    if (!best || best.model === this.backtest().served) {
      return $localize`:@@backtest.servedBest:The forecaster served now missed least over these weeks.`;
    }
    const name = forecasterLabel(best.model);
    const mae = this.decimal(best.mae);
    return $localize`:@@backtest.otherBest:${name}:name: missed least over these weeks, by ${mae}:mae: portions a day. The forecaster served changes only when another beats the baseline over the longer evaluation, so these weeks alone do not change it.`;
  });

  readonly chartForm = computed(() => this.choices.form('forecast-backtest', BACKTEST_FORMS));

  /** Each model's weekly error as a line (the default) or as columns side by side, the baseline dashed as the reference. */
  readonly chartSpec = computed<ChartSpec>(() => {
    const weeks = this.weeks();
    const theme = this.themes.theme();
    const categories = weeks.map(week => formatMenuDate(week.weekOf));
    const others = this.models().filter(model => model.model !== BASELINE_MODEL);
    const series: (SeriesData & { dashed?: boolean })[] = this.models().map(model => {
      const { tone, dashed } = model.model === BASELINE_MODEL
        ? { tone: 'reference' as const, dashed: true }
        : TONES[others.indexOf(model) % TONES.length];
      return { name: forecasterLabel(model.model), values: weeks.map(week => oneDecimal(errorOf(week, model.model))), tone, dashed };
    });
    const config = { title: WORDS.chart, categories, series, theme };
    return this.chartForm() === 'columns' ? groupedBars(config) : lineChart(config);
  });

  readonly weekCsv = computed(() => {
    const weeks = this.weeks();
    const columns: CsvColumn<BacktestWeek>[] = [
      { header: WORDS.weekOf, value: week => week.weekOf },
      { header: WORDS.days, value: week => week.days },
      ...this.models().map(model => ({ header: forecasterLabel(model.model), value: (week: BacktestWeek) => oneDecimal(errorOf(week, model.model)) }))
    ];
    return csvTable(csvFileName('forecast-backtest', weeks[0].weekOf, weeks[weeks.length - 1].weekOf), columns, weeks);
  });

  /** An error to one decimal in the app's locale. */
  protected decimal(value: number): string {
    return formatNumber(oneDecimal(value), this.locale, '1.0-1');
  }
}
