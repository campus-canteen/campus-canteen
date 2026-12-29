import { Component, LOCALE_ID, computed, inject, input } from '@angular/core';
import { IsoDate, Takings } from '../../core/models/api.models';
import { ChartChoiceStore, ChartForm } from '../../core/state/chart-choice.store';
import { CsvColumn, csvFileName, csvTable } from '../../core/export/csv';
import { ChartComponent } from '../../shared/ui/charts/chart.component';
import { ChartChoiceComponent } from '../../shared/ui/charts/chart-choice.component';
import { ChartThemeStore } from '../../shared/ui/charts/chart-theme';
import { ChartSpec, pieChart, stackedBar } from '../../shared/ui/charts/chart-options';
import { ExportCsvComponent } from '../../shared/ui/export-csv.component';
import { TableComponent, TableFrameComponent } from '../../shared/ui/table.component';
import { formatRon } from '../../shared/ui/ron.pipe';

/** The forms of the money taken (D54): one whole of two parts, so a donut or a pie too. */
export const TAKINGS_FORMS: readonly ChartForm[] = ['bar', 'donut', 'pie'];

/** The takings' words (D66), shared by the table, its export and the chart. */
export const TAKINGS_WORDS = {
  title: $localize`:@@takings.title:Takings`,
  fromWallets: $localize`:@@takings.fromWallets:From wallets`,
  atCounter: $localize`:@@takings.atCounter:At the counter`,
  total: $localize`:@@takings.total:Taken in all`,
  refunded: $localize`:@@takings.refunded:Refunded to wallets`,
  keptFromNoShows: $localize`:@@takings.keptFromNoShows:Kept from no-shows`,
  /** Under *From wallets* in the table: said as a part of it, so nobody adds it up. */
  ofWhichKept: $localize`:@@takings.ofWhichKept:Of which kept from no-shows`,
  takenLower: $localize`:@@takings.takenLower:taken`,
  what: $localize`:@@takings.what:What`,
  amount: $localize`:@@takings.amount:Amount (RON)`
} as const;

/** One row of the takings' table. */
interface TakingsRow {
  key: 'takenWallet' | 'takenCounter' | 'total' | 'refunded' | 'keptFromNoShows';
  label: string;
  amount: number;
}

const TAKINGS_CSV: readonly CsvColumn<TakingsRow>[] = [
  { header: TAKINGS_WORDS.what, value: row => row.label },
  { header: TAKINGS_WORDS.amount, value: row => row.amount }
];

/** Two amounts added to the cent, as the API's decimals would. */
export function addRon(a: number, b: number): number {
  return Math.round((a + b) * 100) / 100;
}

/**
 * A day's or a period's money (routes 17 and 30, D66) as the manager reads it: a sentence with the total, the money
 * taken as one bar of wallets and counter (or a donut or a pie, the viewer's form, D54), and a table of every figure,
 * which exports as CSV (`what` names the file, with `from` and `to`). Refunds and the money kept from no-shows are not
 * parts of the whole, so they are only in the table and the sentence. Top-ups and payouts are not takings (R34).
 */
@Component({
  selector: 'cc-takings',
  imports: [ChartComponent, ChartChoiceComponent, ExportCsvComponent, TableFrameComponent, TableComponent],
  template: `
    <div class="flex flex-wrap items-center justify-between gap-x-4 gap-y-2">
      <!-- The heading's level is the page's: a section of Today (2) or of a report under its own heading (3). -->
      @if (level() === 2) { <h2 [id]="headingId()" class="font-display text-section font-bold text-fg" i18n="@@takings.title">Takings</h2> }
      @else { <h3 [id]="headingId()" class="font-display text-xl font-bold text-fg" i18n="@@takings.title">Takings</h3> }
      @if (taken()) { <cc-chart-choice [chartId]="chartId()" [forms]="forms" /> }
    </div>
    <p class="mt-1 text-sm text-fg-muted" data-takings-sentence>{{ sentence() }}</p>
    @if (taken()) { <cc-chart class="mt-4" [spec]="spec()" /> }
    <cc-table-frame class="mt-4" label="Takings" i18n-label="@@takings.title">
      <cc-export-csv ccTableToolbar class="ml-auto" [table]="csv()" />
      <table ccTable data-takings>
        <thead><tr><th scope="col" i18n="@@takings.what">What</th><th scope="col" class="text-right" i18n="@@takings.amount">Amount (RON)</th></tr></thead>
        <tbody>
          @for (row of rows(); track row.key) {
            <tr [attr.data-takings-row]="row.key">
              <td [class.font-semibold]="row.key === 'total'">{{ row.label }}</td>
              <td class="cc-num whitespace-nowrap font-display" [class.font-bold]="row.key === 'total'">{{ ron(row.amount) }}</td>
            </tr>
          }
        </tbody>
      </table>
    </cc-table-frame>
  `,
  host: { class: 'block' }
})
export class TakingsComponent {
  readonly takings = input.required<Takings>();
  /** The chart's id for *Show as* (each place remembers its own form). */
  readonly chartId = input.required<string>();
  readonly headingId = input.required<string>();
  readonly level = input<2 | 3>(2);
  /** The export's file name: `what` and the day, or the period's two days. */
  readonly what = input.required<string>();
  readonly from = input<IsoDate | undefined>(undefined);
  readonly to = input<IsoDate | undefined>(undefined);
  private readonly themes = inject(ChartThemeStore);
  private readonly choices = inject(ChartChoiceStore);
  private readonly locale = inject(LOCALE_ID);
  protected readonly forms = TAKINGS_FORMS;

  readonly total = computed(() => addRon(this.takings().takenWallet, this.takings().takenCounter));
  /** Whether any money was taken: with none, the chart has nothing to draw. */
  readonly taken = computed(() => this.total() > 0);

  readonly rows = computed<TakingsRow[]>(() => {
    const takings = this.takings();
    return [
      { key: 'takenWallet', label: TAKINGS_WORDS.fromWallets, amount: takings.takenWallet },
      { key: 'keptFromNoShows', label: TAKINGS_WORDS.ofWhichKept, amount: takings.keptFromNoShows },
      { key: 'takenCounter', label: TAKINGS_WORDS.atCounter, amount: takings.takenCounter },
      { key: 'total', label: TAKINGS_WORDS.total, amount: this.total() },
      { key: 'refunded', label: TAKINGS_WORDS.refunded, amount: takings.refunded }
    ];
  });

  readonly sentence = computed(() => {
    if (!this.taken()) return $localize`:@@takings.none:No money was taken yet: no order paid from a wallet and none paid at the counter.`;
    const total = this.ron(this.total());
    const wallet = this.ron(this.takings().takenWallet);
    const counter = this.ron(this.takings().takenCounter);
    return $localize`:@@takings.sentence:${total}:total: taken: ${wallet}:wallet: from wallets and ${counter}:counter: at the counter.`;
  });

  readonly spec = computed<ChartSpec>(() => {
    const takings = this.takings();
    const parts = [
      { label: TAKINGS_WORDS.fromWallets, value: takings.takenWallet, tone: 'series-1' as const },
      { label: TAKINGS_WORDS.atCounter, value: takings.takenCounter, tone: 'series-2' as const }
    ];
    const theme = this.themes.theme();
    const form = this.choices.form(this.chartId(), TAKINGS_FORMS);
    if (form !== 'bar') {
      return pieChart({ title: TAKINGS_WORDS.title, theme, donut: form === 'donut', totalLabel: TAKINGS_WORDS.takenLower, parts });
    }
    const spec = stackedBar({
      title: TAKINGS_WORDS.title,
      categories: [TAKINGS_WORDS.total],
      series: parts.map(part => ({ name: part.label, values: [part.value], tone: part.tone })),
      theme
    });
    return { ...spec, height: '5rem' };
  });

  readonly csv = computed(() => csvTable(csvFileName(this.what(), this.from(), this.to()), TAKINGS_CSV, this.rows()));

  ron(amount: number): string {
    return formatRon(amount, this.locale);
  }
}
