import { Component, DestroyRef, LOCALE_ID, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { SpendingApiService } from '../../core/api/spending-api.service';
import { problemMessage } from '../../core/api/api-error';
import { SpendingDish, StudentSpending } from '../../core/models/api.models';
import { CanteenClockStore } from '../../core/state/canteen-clock.store';
import { ChartChoiceStore, ChartForm } from '../../core/state/chart-choice.store';
import { formatMonth, lastMonths } from '../../core/time/canteen-time';
import { ButtonComponent } from '../../shared/ui/button.component';
import { FieldComponent, InputDirective } from '../../shared/ui/field.component';
import { RonPipe, formatRon } from '../../shared/ui/ron.pipe';
import { TableComponent, TableFrameComponent } from '../../shared/ui/table.component';
import { ChartComponent } from '../../shared/ui/charts/chart.component';
import { ChartChoiceComponent } from '../../shared/ui/charts/chart-choice.component';
import { ChartThemeStore } from '../../shared/ui/charts/chart-theme';
import { ChartSpec, SeriesData, groupedBars, lineChart, stackedBar } from '../../shared/ui/charts/chart-options';
import { KpiComponent } from '../../shared/ui/charts/kpi.component';

/** The period the page opens on: the last 6 calendar months up to the API's today, so six rows of months. */
export const SPENDING_DEFAULT_MONTHS = 6;

/** The months' chart in *Show as* (D54): what each place remembers its form under. */
export const SPENDING_CHART_ID = 'spending-months';

/**
 * The forms of the months' chart (D54), the default first: one bar a month split by how it was paid, the two ways as
 * bars side by side, or the month's total as a line. The line needs two months to be one.
 */
export const SPENDING_FORMS: readonly ChartForm[] = ['stacked', 'side-by-side', 'line'];

/** The page's own words (the student's, not the manager's takings): the chart's series, the table's headers, a dish without a name. */
export const SPENDING_WORDS = {
  perMonth: $localize`:@@spending.perMonth:Paid per month`,
  byWallet: $localize`:@@spending.byWallet:By wallet`,
  atCounter: $localize`:@@spending.atCounter:At the counter`,
  total: $localize`:@@spending.total:Total`,
  unnamedDish: $localize`:@@spending.unnamedDish:A dish no longer offered`
} as const;

/**
 * Two amounts' ratio to the cent, as the amounts themselves are; nothing over nothing is 0. Worked out in whole cents,
 * so half a cent always rounds up: 4.35 over 2 is 2.18, where the division in floating point is 2.17499… and gave 2.17.
 */
export function averagePerOrder(total: number, orders: number): number {
  return orders > 0 ? Math.round(Math.round(total * 100) / orders) / 100 : 0;
}

/**
 * The student's spending at `/spending` (route 55, UC-40, R38): what the API says they paid for their lunches in a period
 * of menu dates. It opens on the last six calendar months up to the canteen's today (the API's clock, D31, never the
 * browser's); dates typed before the clock answered are kept. An order paid ahead for a later day is outside that period
 * (R38 counts it on its menu date), so the intro and the empty box say to move the last day forward. The total, the orders counted and the average per order
 * (the total over the orders, to the cent: a presentation, the API has no rule for it) are KPI tiles; the months are a
 * chart in the viewer's form (D54) with the same numbers in a table and a sentence; the dishes with the most money paid
 * are a table, highest first. With no order counted (the API then sends every month as zeros) one empty box replaces
 * them and the form stays. No CSV: exports are the staff's (D51).
 */
@Component({
  selector: 'cc-spending-page',
  imports: [
    FormsModule, ButtonComponent, FieldComponent, InputDirective, RonPipe, KpiComponent, ChartComponent, ChartChoiceComponent,
    TableFrameComponent, TableComponent
  ],
  template: `
    <main class="mx-auto max-w-[900px] px-4 py-6 md:px-8 md:py-10">
      <h1 class="font-display text-4xl font-bold text-fg md:text-5xl" i18n="@@spending.title">Spending</h1>
      <p class="mt-3 max-w-[65ch] text-base text-fg-muted" i18n="@@spending.intro">What you paid for your lunches, each counted on the day of the lunch, not the day you ordered it. An order paid from your wallet counts as soon as you place it, one paid at the counter once you pick it up. A lunch paid ahead shows when the period’s last day reaches its day.</p>

      <!-- The button stays to be pressed again for another period: aria-disabled while its request runs, never disabled, which would drop the focus (DESIGN.md, Accessibility). -->
      <form (ngSubmit)="load()" class="mt-6 flex flex-wrap items-end gap-3" data-spending-period>
        <cc-field label="From" i18n-label="@@field.from" class="w-52"><input ccInput type="date" name="from" [(ngModel)]="from"></cc-field>
        <cc-field label="To" i18n-label="@@field.to" class="w-52"><input ccInput type="date" name="to" [(ngModel)]="to"></cc-field>
        <button ccButton type="submit" class="aria-disabled:border-rim aria-disabled:bg-sunken aria-disabled:text-fg-muted" [disabled]="!from() || !to()" [attr.aria-disabled]="loading() ? true : null">@if (loading()) { <ng-container i18n="@@reports.loading">Loading</ng-container> } @else { <ng-container i18n="@@spending.show">Show spending</ng-container> }</button>
      </form>

      <div aria-live="polite">
        @if (error()) { <div role="alert" class="mt-8 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ error() }}</div> }
      </div>

      @if (spending(); as shown) {
        @if (shown.orders > 0) {
          <!-- An amount with its unit needs a wide tile: one column on a phone, the total on a row of its own up to lg. -->
          <ul class="mt-8 grid grid-cols-1 gap-3 sm:grid-cols-2 lg:grid-cols-3" aria-label="Your spending in numbers" i18n-aria-label="@@spending.inNumbers">
            <li class="sm:col-span-2 lg:col-span-1" data-kpi="total"><cc-kpi label="Paid in all" i18n-label="@@spending.kpi.total" [value]="shown.total" money /></li>
            <li data-kpi="orders"><cc-kpi label="Orders" i18n-label="@@spending.kpi.orders" [value]="shown.orders" /></li>
            <li data-kpi="average"><cc-kpi label="Average per order" i18n-label="@@spending.kpi.average" [value]="average()" money /></li>
          </ul>

          <section class="mt-8 rounded-lg border border-rim bg-surface p-4 md:p-6" aria-labelledby="spending-months-heading" data-spending-months>
            <div class="flex flex-wrap items-center justify-between gap-x-4 gap-y-2">
              <h2 id="spending-months-heading" class="font-display text-xl font-bold text-fg" i18n="@@spending.months">By month</h2>
              <cc-chart-choice [chartId]="chartId" [forms]="forms()" />
            </div>
            <p class="mt-1 text-sm text-fg-muted" data-spending-sentence>{{ sentence() }}</p>
            <cc-chart class="mt-4" [spec]="monthSpec()" />
            <cc-table-frame class="mt-4" label="Paid per month" i18n-label="@@spending.perMonth">
              <!-- The total right after the month: on a phone it is in view without scrolling the frame. -->
              <table ccTable [stickyFirst]="true" data-months>
                <thead>
                  <tr>
                    <th scope="col" i18n="@@spending.month">Month</th>
                    <th scope="col" class="text-right" i18n="@@spending.total">Total</th>
                    <th scope="col" class="text-right" i18n="@@spending.byWallet">By wallet</th>
                    <th scope="col" class="text-right" i18n="@@spending.atCounter">At the counter</th>
                    <th scope="col" class="text-right" i18n="@@spending.kpi.orders">Orders</th>
                  </tr>
                </thead>
                <tbody>
                  @for (month of months(); track month.month) {
                    <tr [attr.data-month]="month.month">
                      <td class="whitespace-nowrap font-display">{{ monthName(month.month) }}</td>
                      <td class="cc-num font-bold" data-money="total">{{ month.total | ron }}</td>
                      <td class="cc-num" data-money="wallet">{{ month.wallet | ron }}</td>
                      <td class="cc-num" data-money="atCounter">{{ month.atCounter | ron }}</td>
                      <td class="cc-num" data-orders>{{ month.orders }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            </cc-table-frame>
          </section>

          <section class="mt-8 rounded-lg border border-rim bg-surface p-4 md:p-6" aria-labelledby="spending-dishes-heading" data-spending-dishes>
            <h2 id="spending-dishes-heading" class="font-display text-xl font-bold text-fg" i18n="@@spending.dishes">Dishes you paid most for</h2>
            <p class="mt-1 text-sm text-fg-muted" i18n="@@spending.dishesHint">The dishes that took the most of your money in this period, the highest first.</p>
            <cc-table-frame class="mt-4" label="Dishes you paid most for" i18n-label="@@spending.dishes">
              <table ccTable [stickyFirst]="true" data-top-dishes>
                <thead>
                  <tr>
                    <th scope="col" i18n="@@dishes.dish">Dish</th>
                    <th scope="col" class="text-right" i18n="@@manage.portions">Portions</th>
                    <th scope="col" class="text-right" i18n="@@wallet.amount">Amount</th>
                  </tr>
                </thead>
                <tbody>
                  @for (dish of dishes(); track dish.menuItemId) {
                    <tr [attr.data-dish]="dish.menuItemId">
                      <td [class.text-fg-muted]="!dish.name">{{ dishName(dish) }}</td>
                      <td class="cc-num" data-portions>{{ dish.portions }}</td>
                      <td class="cc-num font-bold" data-money="amount">{{ dish.amount | ron }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            </cc-table-frame>
          </section>
        } @else {
          <div class="mt-8 rounded-lg border border-dashed border-rim-strong bg-surface p-8" data-empty-spending>
            <p class="font-display text-xl font-bold text-fg" i18n="@@spending.empty">Nothing paid in this period.</p>
            <p class="mt-1 text-sm text-fg-muted" i18n="@@spending.emptyHint">No lunch you paid for falls between these dates. A lunch ordered for a later day counts on that day: move the last day forward to see it.</p>
          </div>
        }
      } @else if (loading()) {
        <div class="mt-8 rounded border border-rim bg-surface p-10 text-center text-sm text-fg-muted" role="status" data-spending-loading i18n="@@spending.loading">Loading your spending…</div>
      }
    </main>
  `
})
export class SpendingPageComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly api = inject(SpendingApiService);
  private readonly themes = inject(ChartThemeStore);
  private readonly choices = inject(ChartChoiceStore);
  private readonly locale = inject(LOCALE_ID);
  protected readonly chartId = SPENDING_CHART_ID;

  readonly from = signal('');
  readonly to = signal('');
  readonly spending = signal<StudentSpending | null>(null);
  /** True from the start: the page waits for the canteen's today before it can ask for anything. */
  readonly loading = signal(true);
  readonly error = signal('');

  /** The months oldest first and the dishes by the money paid, highest first (the API sends them so; sorted again, rule 6). */
  readonly months = computed(() => [...(this.spending()?.months ?? [])].sort((a, b) => a.month.localeCompare(b.month)));
  readonly dishes = computed(() => [...(this.spending()?.topDishes ?? [])].sort((a, b) => b.amount - a.amount));
  readonly average = computed(() => averagePerOrder(this.spending()?.total ?? 0, this.spending()?.orders ?? 0));

  /** The period's money in words, with how it was paid: the chart's numbers as text. */
  readonly sentence = computed(() => {
    const spending = this.spending();
    if (!spending) return '';
    const total = formatRon(spending.total, this.locale);
    const wallet = formatRon(spending.wallet, this.locale);
    const counter = formatRon(spending.atCounter, this.locale);
    return $localize`:@@spending.sentence:${total}:total: paid: ${wallet}:wallet: from your wallet and ${counter}:counter: at the counter.`;
  });

  /** *Line* only from two months on; the form shown is the viewer's when offered, else the default. */
  readonly forms = computed<readonly ChartForm[]>(() => (this.months().length > 1 ? SPENDING_FORMS : SPENDING_FORMS.filter(form => form !== 'line')));
  readonly form = computed(() => this.choices.form(SPENDING_CHART_ID, this.forms()));

  /**
   * The months, oldest first: one bar each split into wallet and counter (the default), the two as bars side by side,
   * or each month's total as a line. Both bar forms run the months down the side, as Today's and the day report's pair
   * does: switching the form never turns the chart, and on a phone every month keeps its own labelled row.
   */
  readonly monthSpec = computed<ChartSpec>(() => {
    const months = this.months();
    const theme = this.themes.theme();
    const categories = months.map(month => formatMonth(month.month));
    const form = this.form();
    if (form === 'line') {
      const total: SeriesData = { name: SPENDING_WORDS.total, values: months.map(month => month.total), tone: 'series-1' };
      return lineChart({ title: SPENDING_WORDS.perMonth, categories, series: [total], theme });
    }
    const series: SeriesData[] = [
      { name: SPENDING_WORDS.byWallet, values: months.map(month => month.wallet), tone: 'series-1' },
      { name: SPENDING_WORDS.atCounter, values: months.map(month => month.atCounter), tone: 'series-2' }
    ];
    const config = { title: SPENDING_WORDS.perMonth, categories, series, theme };
    return form === 'side-by-side' ? groupedBars({ ...config, horizontal: true }) : stackedBar(config);
  });

  constructor() {
    inject(CanteenClockStore).load().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: settings => {
        this.fillPeriod(settings.today);
        this.read();
      },
      error: (error: unknown) => {
        this.loading.set(false);
        this.error.set(problemMessage(error, $localize`:@@menus.settingsFailed:The canteen settings could not be loaded.`));
      }
    });
  }

  /** The form's submit: the period typed, once nothing else is on its way (a press while one is, is ignored). */
  load(): void {
    if (!this.loading()) this.read();
  }

  monthName(month: string): string {
    return formatMonth(month);
  }

  dishName(dish: SpendingDish): string {
    return dish.name || SPENDING_WORDS.unnamedDish;
  }

  private read(): void {
    const from = this.from();
    const to = this.to();
    if (!from || !to) {
      this.loading.set(false);
      return;
    }
    this.loading.set(true);
    this.error.set('');
    this.api.getMySpending(from, to).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: spending => { this.spending.set(spending); this.loading.set(false); },
      error: (error: unknown) => {
        this.loading.set(false);
        this.spending.set(null);
        this.error.set(problemMessage(error, $localize`:@@spending.loadFailed:Your spending could not be loaded. Please try again.`));
      }
    });
  }

  /** The last six calendar months up to the API's today, for the fields the student has not filled in yet (rule 8). */
  private fillPeriod(today: string): void {
    const period = lastMonths(today, SPENDING_DEFAULT_MONTHS);
    if (!this.to()) this.to.set(period.to);
    if (!this.from()) this.from.set(period.from);
  }
}
