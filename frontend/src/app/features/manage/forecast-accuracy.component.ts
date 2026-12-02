import { Component, computed, inject, input } from '@angular/core';
import { ForecastAccuracy, ForecastAccuracyDay } from '../../core/models/api.models';
import { CsvColumn, csvFileName, csvTable } from '../../core/export/csv';
import { formatMenuDate } from '../../core/time/canteen-time';
import { ExportCsvComponent } from '../../shared/ui/export-csv.component';
import { TableComponent, TableFrameComponent } from '../../shared/ui/table.component';
import { ChartComponent } from '../../shared/ui/charts/chart.component';
import { ChartThemeStore } from '../../shared/ui/charts/chart-theme';
import { ChartSpec, SeriesData, divergingColumns, groupedBars, lineChart } from '../../shared/ui/charts/chart-options';
import { ChartChoiceStore, ChartForm } from '../../core/state/chart-choice.store';
import { KpiComponent } from '../../shared/ui/charts/kpi.component';
import { BASELINE_MODEL, forecasterLabel } from './forecast-labels';

/** The forms of the accuracy chart (D54): lines first, the default; *Show as* sits in the page's section heading. */
export const ACCURACY_FORMS: readonly ChartForm[] = ['lines', 'columns', 'difference'];

/** An error as the page shows it: one decimal, so 6.34647… portions read as 6.3. */
export const oneDecimal = (value: number) => Math.round(value * 10) / 10;

/** A forecast's miss on a day, signed: "+5" forecast more than was ordered, "−3" fewer, "0" exact. */
export function difference(forecast: number, ordered: number): string {
  const delta = forecast - ordered;
  return delta > 0 ? `+${delta}` : delta < 0 ? `−${-delta}` : '0';
}

const DAY_CSV: readonly CsvColumn<ForecastAccuracyDay>[] = [
  { header: 'Date', value: day => day.date },
  { header: 'Ordered', value: day => day.ordered },
  { header: 'Forecast', value: day => day.forecast },
  { header: 'Baseline', value: day => day.baseline }
];

/**
 * How accurate the forecast has been (route 31, D52, Sprint 6 item 3, step FA2) as the Forecast page shows it: which
 * forecaster answered, the days checked and both errors as KPI tiles and in words, the portions ordered against the
 * forecast as a line chart, and each day as a table that exports as CSV. While the baseline answers (D44, our history),
 * the forecast *is* the baseline: the page says so and draws one forecast line, not two identical ones. Display only
 * (R10). The chart's form is the viewer's (D54): lines, columns, or the forecast's difference above and below zero.
 */
@Component({
  selector: 'cc-forecast-accuracy',
  imports: [KpiComponent, ChartComponent, TableFrameComponent, TableComponent, ExportCsvComponent],
  template: `
    <ul class="mt-4 grid grid-cols-2 gap-3 sm:grid-cols-3" [class]="kpiColumns()" aria-label="The forecast's accuracy in numbers">
      <li><cc-kpi label="Days checked" [value]="days().length" /></li>
      <li><cc-kpi label="Off by, portions a day" [value]="forecastMae()" /></li>
      <li><cc-kpi label="Off by, % of ordered" [value]="forecastMape()" /></li>
      @if (!sameAsBaseline()) {
        <li><cc-kpi label="Baseline off by, portions" [value]="baselineMae()" /></li>
        <li><cc-kpi label="Baseline off by, %" [value]="baselineMape()" /></li>
      }
    </ul>
    <p class="mt-4 max-w-[65ch] text-sm text-fg" data-accuracy-summary>{{ sentence() }}</p>
    <dl class="mt-4 grid gap-x-8 gap-y-3 text-sm sm:grid-cols-2">
      <div><dt class="text-fg-muted">Forecaster</dt><dd class="mt-0.5 font-semibold text-fg" data-accuracy-forecaster>{{ forecaster() }}</dd></div>
      <div><dt class="text-fg-muted">Days checked</dt><dd class="mt-0.5 text-fg">{{ format(days()[0].date) }} to {{ format(days().at(-1)!.date) }}</dd></div>
    </dl>
    <cc-chart class="mt-6" [spec]="chartSpec()" />
    <cc-table-frame class="mt-6" label="Portions ordered and forecast per day">
      <cc-export-csv ccTableToolbar class="ml-auto" [table]="dayCsv()" />
      <table ccTable [stickyFirst]="true" data-accuracy-days>
        <thead>
          <tr>
            <th scope="col">Day</th>
            <th scope="col" class="text-right">Ordered</th>
            <th scope="col" class="text-right">Forecast</th>
            <th scope="col" class="text-right">Difference</th>
            @if (!sameAsBaseline()) {
              <th scope="col" class="text-right">Baseline</th>
              <th scope="col" class="whitespace-nowrap text-right">Baseline difference</th>
            }
          </tr>
        </thead>
        <tbody>
          @for (day of days(); track day.date) {
            <tr>
              <td class="whitespace-nowrap font-display">{{ format(day.date) }}</td>
              <td class="cc-num">{{ day.ordered }}</td>
              <td class="cc-num">{{ day.forecast }}</td>
              <td class="cc-num text-fg-muted">{{ difference(day.forecast, day.ordered) }}</td>
              @if (!sameAsBaseline()) {
                <td class="cc-num">{{ day.baseline }}</td>
                <td class="cc-num text-fg-muted">{{ difference(day.baseline, day.ordered) }}</td>
              }
            </tr>
          }
        </tbody>
      </table>
    </cc-table-frame>
    <p class="mt-2 text-sm text-fg-muted">The difference is the forecast less the portions ordered: above zero, it said more than was ordered.</p>
  `,
  host: { class: 'block' }
})
export class ForecastAccuracyComponent {
  /** Never empty: the API answers `Forecast.NotEnoughHistory` instead of a day-less accuracy. */
  readonly accuracy = input.required<ForecastAccuracy>();
  private readonly themes = inject(ChartThemeStore);
  private readonly choices = inject(ChartChoiceStore);
  protected readonly format = formatMenuDate;
  protected readonly difference = difference;

  /** Oldest first (the API returns them so; sorted again, angular-frontend rule 6). */
  readonly days = computed(() => [...this.accuracy().days].sort((a, b) => a.date.localeCompare(b.date)));
  /** The baseline answered (D44), so its forecast is the baseline's on every day. */
  readonly sameAsBaseline = computed(() => this.accuracy().model === BASELINE_MODEL);
  /** Five tiles from lg when the baseline's own errors show too. */
  readonly kpiColumns = computed(() => (this.sameAsBaseline() ? '' : 'lg:grid-cols-5'));
  readonly forecaster = computed(() => forecasterLabel(this.accuracy().model));
  readonly forecastMae = computed(() => oneDecimal(this.accuracy().forecastMae));
  readonly forecastMape = computed(() => oneDecimal(this.accuracy().forecastMape));
  readonly baselineMae = computed(() => oneDecimal(this.accuracy().baselineMae));
  readonly baselineMape = computed(() => oneDecimal(this.accuracy().baselineMape));

  /** Both errors in words, and which did better when the forecaster is not the baseline (a no-break space keeps "6.3 %" whole). */
  readonly sentence = computed(() => {
    const said = `One working day ahead, the forecast was off by ${this.forecastMae()} portions a day on average, ${this.forecastMape()}\u00a0% of the portions ordered`;
    if (this.sameAsBaseline()) return `${said}. The baseline answered, so the forecast and the baseline are the same here.`;
    const [forecast, baseline] = [this.forecastMae(), this.baselineMae()];
    const verdict = forecast < baseline ? 'The forecast did better than the baseline.'
      : forecast > baseline ? 'The baseline did better than the forecast.' : 'Both did as well.';
    return `${said}; the baseline by ${baseline}, ${this.baselineMape()}\u00a0%. ${verdict}`;
  });

  readonly chartForm = computed(() => this.choices.form('forecast-accuracy', ACCURACY_FORMS));

  /**
   * Ordered against forecast (and the baseline when another forecaster answered) as lines (the default) or columns
   * side by side, or each day's difference, the forecast less the portions ordered, above and below zero, as the
   * table's *Difference* column says it.
   */
  readonly chartSpec = computed<ChartSpec>(() => {
    const days = this.days();
    const theme = this.themes.theme();
    const categories = days.map(day => formatMenuDate(day.date));
    const form = this.chartForm();
    if (form === 'difference') {
      return divergingColumns({
        title: 'Forecast less the portions ordered, one working day ahead', categories, theme, overName: 'Forecast more', underName: 'Forecast fewer',
        values: days.map(day => day.forecast - day.ordered)
      });
    }
    const series: (SeriesData & { dashed?: boolean })[] = [
      { name: 'Ordered', values: days.map(day => day.ordered), tone: 'series-1' },
      { name: 'Forecast', values: days.map(day => day.forecast), tone: 'series-2', dashed: true },
      ...(this.sameAsBaseline() ? [] : [{ name: 'Baseline', values: days.map(day => day.baseline), tone: 'reference' as const, dashed: true }])
    ];
    const config = { title: 'Portions ordered and forecast one working day ahead', categories, series, theme };
    return form === 'columns' ? groupedBars(config) : lineChart(config);
  });

  readonly dayCsv = computed(() => {
    const days = this.days();
    return csvTable(csvFileName('forecast-accuracy', days[0].date, days.at(-1)!.date), DAY_CSV, days);
  });
}
