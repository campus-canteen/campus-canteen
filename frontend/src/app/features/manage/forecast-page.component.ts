import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { ForecastApiService } from '../../core/api/forecast-api.service';
import { historyShortfall, problemCode, problemMessage } from '../../core/api/api-error';
import { DemandForecast, ForecastAccuracy, ForecastBacktest, ForecastDay, ForecastDish, Guid, IsoDate } from '../../core/models/api.models';
import { CsvColumn, csvFileName, csvTable } from '../../core/export/csv';
import { formatMenuDate } from '../../core/time/canteen-time';
import { ChipComponent } from '../../shared/ui/chip.component';
import { ExportCsvComponent } from '../../shared/ui/export-csv.component';
import { TableComponent, TableFrameComponent } from '../../shared/ui/table.component';
import { ChartComponent } from '../../shared/ui/charts/chart.component';
import { ChartThemeStore } from '../../shared/ui/charts/chart-theme';
import { ChartSpec, columnChart, lineChart } from '../../shared/ui/charts/chart-options';
import { ChartChoiceComponent } from '../../shared/ui/charts/chart-choice.component';
import { ChartChoiceStore, ChartForm } from '../../core/state/chart-choice.store';
import { ACCURACY_FORMS } from './forecast-accuracy.component';

/** The forms of the days ahead (D54): columns with whiskers first, the default, or a line with the range as a band. */
export const FORECAST_DAY_FORMS: readonly ChartForm[] = ['columns', 'line'];
import { ForecastAccuracyComponent } from './forecast-accuracy.component';
import { BACKTEST_FORMS, ForecastBacktestComponent } from './forecast-backtest.component';
import { MODE_LABELS } from './forecast-labels';
import { MANAGE_WORDS, dateSpan, rangeText } from './manage-words';
import { LikedComponent } from './liked.component';
import { NOT_RATED, RecentLike, recentLikes } from './recent-likes';

/** A dish of the published menus with its forecast on each day it is served (by date). */
export interface DishRow {
  menuItemId: Guid;
  name: string;
  byDate: ReadonlyMap<IsoDate, ForecastDish>;
}

const hasRange = (value: { lower: number; upper: number }) => value.lower < value.upper;

const DAY_CSV: readonly CsvColumn<ForecastDay>[] = [
  { header: MANAGE_WORDS.date, value: day => day.date },
  { header: MANAGE_WORDS.portions, value: day => day.portions },
  { header: MANAGE_WORDS.likelyLow, value: day => day.lower },
  { header: MANAGE_WORDS.likelyHigh, value: day => day.upper }
];

const DISH_CSV: readonly CsvColumn<ForecastDish & { date: IsoDate }>[] = [
  { header: MANAGE_WORDS.date, value: dish => dish.date },
  { header: MANAGE_WORDS.dish, value: dish => dish.name },
  { header: MANAGE_WORDS.portions, value: dish => dish.portions },
  { header: MANAGE_WORDS.likelyLow, value: dish => dish.lower },
  { header: MANAGE_WORDS.likelyHigh, value: dish => dish.upper }
];

/** The chart's name, its accessible name's start too. */
const DAY_CHART_TITLE = $localize`:@@forecast.dayChart:Portions forecast per working day`;

type ForecastView = 'plan' | 'accuracy';

/**
 * The AI module's answer for the kitchen (UC-10, README §10; D51, step UI3): the total portions for each of the next
 * 5 working days as columns with the likely range as whiskers and as a table, then *Per dish*, one table of the
 * published menus' dishes by day (D45), with which forecaster answered and the history it read; then *How accurate it
 * has been* (route 31, D52, step FA2) and *Which forecaster misses least* (route 69, D73, Sprint 9 item 3), each loaded
 * on its own so every answer shows without the others. Every table exports
 * as CSV. A suggestion only: it never fills in a form or changes stock (R10); the manager sets the portions in Menus.
 * *Per dish* shows each dish's liked share over the last 30 days beside its name (Sprint 8 item 4, `recentLikes`, route
 * 30): a display only, the forecast's numbers never use it (R10, README §10); not in the export.
 */
@Component({
  selector: 'cc-forecast-page',
  imports: [ChipComponent, RouterLink, ChartComponent, ChartChoiceComponent, TableFrameComponent, TableComponent, ExportCsvComponent, ForecastAccuracyComponent, ForecastBacktestComponent, LikedComponent],
  template: `
    <main class="mx-auto max-w-[1400px] px-4 py-6 md:px-8 md:py-8 xl:px-12">
      <h1 class="font-display text-page font-bold text-fg" i18n="@@nav.forecast">Forecast</h1>
      <p class="mt-3 max-w-[65ch] text-base text-fg-muted" i18n="@@forecast.intro">Portions the whole canteen is likely to sell on each of the next working days, from past orders. A suggestion for planning: the portions you publish are always yours to set.</p>

      <div class="mt-6 flex flex-wrap gap-2" role="group" aria-label="Show" i18n-aria-label="@@forecast.show">
        <button ccChip type="button" [pressed]="view() === 'plan'" (click)="show('plan')" i18n="@@forecast.plan">Plan</button>
        <button ccChip type="button" [pressed]="view() === 'accuracy'" (click)="show('accuracy')" i18n="@@forecast.accuracy">Accuracy</button>
      </div>

      @if (view() === 'plan') {
      @if (error()) {
        <p role="alert" class="mt-8 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ error() }}</p>
      } @else if (forecast(); as result) {
        <section aria-labelledby="chart-heading" class="mt-6 rounded-lg border border-rim bg-surface p-4 lg:p-5">
          <div class="flex flex-wrap items-center justify-between gap-x-4 gap-y-2">
            <!-- The API answers 1 to 10 days (5 by default): Romanian's "few" form, so one message, no plural. -->
            <h2 id="chart-heading" class="mr-auto font-display text-section font-bold text-fg" i18n="@@forecast.daysHeading">Portions per day, next {{ result.days.length }} working days</h2>
            <cc-chart-choice chartId="forecast-days" [forms]="dayForms" /><cc-export-csv [table]="dayCsv()" />
          </div>
          <cc-chart class="mt-4" [spec]="daySpec()" />
          <cc-table-frame class="mt-6" label="Forecast portions per working day" i18n-label="@@forecast.daysTable">
            <table ccTable data-days>
              <thead><tr><th scope="col" i18n="@@orders.day">Day</th><th scope="col" class="text-right" i18n="@@manage.portions">Portions</th><th scope="col" class="text-right" i18n="@@chart.likelyRange">Likely range</th></tr></thead>
              <tbody>
                @for (day of result.days; track day.date) {
                  <tr>
                    <td class="whitespace-nowrap font-display font-semibold">{{ format(day.date) }}</td>
                    <td class="cc-num">{{ day.portions }}</td>
                    <td class="cc-num text-fg-muted">{{ range(day) }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </cc-table-frame>
        </section>

        <section aria-labelledby="dishes-heading" class="mt-6 rounded-lg border border-rim bg-surface p-4 lg:p-5" data-per-dish>
          <div class="flex flex-wrap items-center justify-between gap-x-4 gap-y-2">
            <h2 id="dishes-heading" class="font-display text-section font-bold text-fg" i18n="@@forecast.perDish">Per dish</h2>
            @if (dishRows().length) { <cc-export-csv [table]="dishCsv()" /> }
          </div>
          <p class="mt-2 max-w-[65ch] text-sm text-fg-muted" i18n="@@forecast.perDishHint">Each published menu shares out its day by how each dish has sold beside the others on past menus.</p>
          @if (unpublished().length) {
            <p class="mt-2 max-w-[65ch] text-sm text-fg" data-unpublished i18n="@@forecast.unpublished">No menu published yet for {{ unpublished().join(', ') }}. <a routerLink="/manage/menus" class="font-semibold text-fg underline underline-offset-2">Menus</a> shares out the total over the dishes you choose.</p>
          }
          @if (dishRows().length) {
            <cc-table-frame class="mt-4" label="Forecast portions per dish and day" i18n-label="@@forecast.dishTable">
              <table ccTable [stickyFirst]="true" data-dish-days>
                <thead>
                  <tr>
                    <th scope="col" i18n="@@dishes.dish">Dish</th>
                    <th scope="col" class="whitespace-nowrap text-right" i18n="@@manage.liked30">Liked (30 days)</th>
                    @for (day of result.days; track day.date) {
                      <th scope="col" class="whitespace-nowrap text-right">{{ format(day.date) }}@if (!day.dishes.length) {<span class="block font-normal" i18n="@@forecast.noMenuYet">No menu yet</span>}</th>
                    }
                  </tr>
                </thead>
                <tbody>
                  @for (row of dishRows(); track row.menuItemId) {
                    <tr>
                      <td class="min-w-[9rem]">{{ row.name }}</td>
                      @let liked = like(row.menuItemId);
                      <td class="cc-num whitespace-nowrap" data-liked><cc-liked [share]="liked.likedShare" [ratings]="liked.ratings" /></td>
                      @for (day of result.days; track day.date) {
                        <td class="cc-num">
                          @if (row.byDate.get(day.date); as dish) {
                            <span class="block font-semibold">{{ dish.portions }}</span>
                            @if (hasRange(dish)) { <span class="block whitespace-nowrap text-fg-muted">{{ range(dish) }}</span> }
                          } @else {
                            <span aria-hidden="true" class="text-fg-muted">–</span><span class="sr-only" i18n="@@forecast.notOnMenu">Not on this menu</span>
                          }
                        </td>
                      }
                    </tr>
                  }
                </tbody>
              </table>
            </cc-table-frame>
          }
        </section>
        <dl class="mt-6 grid gap-x-8 gap-y-3 text-sm sm:grid-cols-2">
          <div><dt class="text-fg-muted" i18n="@@forecast.forecaster">Forecaster</dt><dd class="mt-0.5 font-semibold text-fg">{{ modeLabel() }}</dd></div>
          <!-- At least 5 days (the API's minimum history), so English needs no singular; Romanian words it as "zile lucrătoare: {n}". -->
          <div><dt class="text-fg-muted" i18n="@@forecast.historyRead">History read</dt><dd class="mt-0.5 text-fg" i18n="@@forecast.history"><span class="font-display">{{ result.historyDays }}</span> working days, {{ historySpan() }}</dd></div>
        </dl>
        <!-- The API's note is always this one sentence (R10), so the UI says it in its own language. -->
        <p class="mt-4 max-w-[65ch] text-sm text-fg" i18n="@@forecast.note">Suggestion only. Stock is never changed automatically.</p>
      } @else {
        <p class="mt-8 text-sm text-fg-muted" i18n="@@forecast.loading">Loading the forecast.</p>
      }
      } @else {

      <section aria-labelledby="accuracy-heading" class="mt-6 rounded-lg border border-rim bg-surface p-4 lg:p-5" data-accuracy>
        <div class="flex flex-wrap items-center justify-between gap-x-4 gap-y-2">
          <h2 id="accuracy-heading" class="font-display text-section font-bold text-fg" i18n="@@accuracy.heading">How accurate it has been</h2>
          @if (accuracy()) { <cc-chart-choice chartId="forecast-accuracy" [forms]="accuracyForms" /> }
        </div>
        <p class="mt-2 max-w-[65ch] text-sm text-fg-muted" i18n="@@accuracy.intro">The last working days with orders, each forecast the way it would have been the working day before, from the orders until then, against the portions ordered.</p>
        @if (accuracyError()) {
          <p role="alert" class="mt-4 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ accuracyError() }}</p>
        } @else if (accuracyShort()) {
          <div class="mt-4 rounded border border-dashed border-rim-strong p-6" data-accuracy-short>
            <p class="font-display text-xl font-bold text-fg" i18n="@@accuracy.short">Not enough days with orders to check it yet.</p>
            <p class="mt-1 text-sm text-fg-muted">{{ accuracyShort() }}</p>
          </div>
        } @else if (accuracy(); as checked) {
          <cc-forecast-accuracy [accuracy]="checked" />
        } @else {
          <p class="mt-4 text-sm text-fg-muted" i18n="@@accuracy.loading">Checking the forecast against past orders.</p>
        }
      </section>

      <section aria-labelledby="backtest-heading" class="mt-6 rounded-lg border border-rim bg-surface p-4 lg:p-5" data-backtest>
        <div class="flex flex-wrap items-center justify-between gap-x-4 gap-y-2">
          <h2 id="backtest-heading" class="font-display text-section font-bold text-fg" i18n="@@backtest.heading">Which forecaster misses least</h2>
          @if (backtest()) { <cc-chart-choice chartId="forecast-backtest" [forms]="backtestForms" /> }
        </div>
        <p class="mt-2 max-w-[65ch] text-sm text-fg-muted" i18n="@@backtest.intro">The last weeks with orders, each forecast the way it would have been from the orders before it, by every forecaster compared: the one served now, the baseline and the others the canteen weighed.</p>
        @if (backtestError()) {
          <p role="alert" class="mt-4 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ backtestError() }}</p>
        } @else if (backtestShort()) {
          <div class="mt-4 rounded border border-dashed border-rim-strong p-6" data-backtest-short>
            <p class="font-display text-xl font-bold text-fg" i18n="@@backtest.short">Not enough weeks with orders to compare yet.</p>
            <p class="mt-1 text-sm text-fg-muted">{{ backtestShort() }}</p>
          </div>
        } @else if (backtest(); as compared) {
          <cc-forecast-backtest [backtest]="compared" />
        } @else {
          <p class="mt-4 text-sm text-fg-muted" i18n="@@backtest.loading">Comparing the forecasters on past weeks.</p>
        }
      </section>
      }
    </main>
  `
})
export class ForecastPageComponent {
  private readonly api = inject(ForecastApiService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly themes = inject(ChartThemeStore);
  private readonly choices = inject(ChartChoiceStore);
  protected readonly dayForms = FORECAST_DAY_FORMS;
  protected readonly accuracyForms = ACCURACY_FORMS;
  protected readonly backtestForms = BACKTEST_FORMS;
  readonly forecast = signal<DemandForecast | null>(null);
  /** The last 30 days' ratings per dish (route 30); empty until it answers or when it fails. */
  readonly likes = recentLikes();
  readonly error = signal('');
  /** Planning the next days, or how good the forecast is: two questions, asked at different times. */
  readonly view = signal<ForecastView>('plan');
  private checked = false;
  readonly accuracy = signal<ForecastAccuracy | null>(null);
  readonly accuracyError = signal('');
  /** The API's reason when there are too few days with orders to check (`Forecast.NotEnoughHistory`): an empty state. */
  readonly accuracyShort = signal('');
  /** The forecasters compared on past weeks (route 69, D73), with its own states like the accuracy's. */
  readonly backtest = signal<ForecastBacktest | null>(null);
  readonly backtestError = signal('');
  readonly backtestShort = signal('');
  readonly modeLabel = computed(() => {
    const result = this.forecast();
    return result ? MODE_LABELS[result.mode] : '';
  });
  protected readonly format = formatMenuDate;
  protected readonly hasRange = hasRange;

  private readonly days = computed(() => this.forecast()?.days ?? []);

  readonly dayForm = computed(() => this.choices.form('forecast-days', FORECAST_DAY_FORMS));

  /**
   * The days ahead as columns of their portions with the likely range as a whisker (the default), or as a line with
   * the range as a band; either way the range only when the forecaster gives one (SSA, not the baseline).
   */
  readonly daySpec = computed<ChartSpec>(() => {
    const days = this.days();
    const theme = this.themes.theme();
    const categories = days.map(day => formatMenuDate(day.date));
    if (this.dayForm() === 'line') {
      return lineChart({
        title: DAY_CHART_TITLE,
        categories,
        series: [{ name: MANAGE_WORDS.portions, values: days.map(day => day.portions), tone: 'series-1' }],
        ...(days.some(hasRange) ? { band: { name: MANAGE_WORDS.likelyRange, lower: days.map(day => day.lower), upper: days.map(day => day.upper) } } : {}),
        theme
      });
    }
    return columnChart({
      title: DAY_CHART_TITLE,
      valueName: MANAGE_WORDS.portions,
      categories,
      values: days.map(day => day.portions),
      ranges: days.map(day => (hasRange(day) ? { lower: day.lower, upper: day.upper } : null)),
      theme
    });
  });

  /** Every dish of the days' published menus, by name, with its forecast on each day it is served (D45). */
  readonly dishRows = computed<DishRow[]>(() => {
    const rows = new Map<Guid, { menuItemId: Guid; name: string; byDate: Map<IsoDate, ForecastDish> }>();
    for (const day of this.days()) {
      for (const dish of day.dishes) {
        const row = rows.get(dish.menuItemId) ?? { menuItemId: dish.menuItemId, name: dish.name, byDate: new Map() };
        row.byDate.set(day.date, dish);
        rows.set(dish.menuItemId, row);
      }
    }
    return [...rows.values()].sort((a, b) => a.name.localeCompare(b.name));
  });
  /** The days without a published menu, as the page names them. */
  readonly unpublished = computed(() => this.days().filter(day => !day.dishes.length).map(day => formatMenuDate(day.date)));

  readonly dayCsv = computed(() => csvTable(this.fileName('forecast'), DAY_CSV, this.days()));
  /** One row per day and dish, by day then by name. */
  readonly dishCsv = computed(() => csvTable(this.fileName('forecast-per-dish'), DISH_CSV,
    this.days().flatMap(day => [...day.dishes].sort((a, b) => a.name.localeCompare(b.name)).map(dish => ({ ...dish, date: day.date })))));

  constructor() {
    this.api.getForecast().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: forecast => this.forecast.set(forecast),
      error: (error: unknown) => this.error.set(problemMessage(error, $localize`:@@forecast.loadFailed:The forecast could not be loaded.`))
    });
  }

  /** Switches the view; the accuracy and the comparison load the first time they are shown. */
  show(view: ForecastView): void {
    this.view.set(view);
    if (view === 'plan' || this.checked) return;
    this.checked = true;
    // The app-wide message for Forecast.NotEnoughHistory is the forecast's; the accuracy needs other days, which the
    // API's detail counts, so the empty state says how many under its own heading.
    this.api.getAccuracy().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: accuracy => this.accuracy.set(accuracy),
      error: (error: unknown) => (problemCode(error) === 'Forecast.NotEnoughHistory'
        ? this.accuracyShort.set(historyShortfall(error))
        : this.accuracyError.set(problemMessage(error, $localize`:@@accuracy.loadFailed:How accurate the forecast has been could not be loaded.`)))
    });
    this.api.getBacktest().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: backtest => this.backtest.set(backtest),
      error: (error: unknown) => (problemCode(error) === 'Forecast.NotEnoughHistory'
        ? this.backtestShort.set(historyShortfall(error))
        : this.backtestError.set(problemMessage(error, $localize`:@@backtest.loadFailed:The forecasters' comparison could not be loaded.`)))
    });
  }

  /** The history the forecast read, from its first day to its last. */
  historySpan(): string {
    const result = this.forecast();
    return result ? dateSpan(formatMenuDate(result.historyFrom), formatMenuDate(result.historyTo)) : '';
  }

  /** A dish's last 30 days' ratings, or none (the dash). */
  like(id: Guid): RecentLike {
    return this.likes().get(id) ?? NOT_RATED;
  }

  range(value: { lower: number; upper: number }): string {
    return hasRange(value) ? rangeText(value.lower, value.upper) : $localize`:@@forecast.noRange:No range`;
  }

  private fileName(what: string): string {
    const days = this.days();
    return csvFileName(what, days[0]?.date ?? '', days.at(-1)?.date);
  }
}
