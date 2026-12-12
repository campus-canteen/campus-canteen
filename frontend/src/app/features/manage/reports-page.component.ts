import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ReportsApiService } from '../../core/api/reports-api.service';
import { problemCode, problemMessage } from '../../core/api/api-error';
import { DailyReport, PeriodReport } from '../../core/models/api.models';
import { CanteenClockStore } from '../../core/state/canteen-clock.store';
import { addDays, formatMenuDate } from '../../core/time/canteen-time';
import { ButtonComponent } from '../../shared/ui/button.component';
import { ChipComponent } from '../../shared/ui/chip.component';
import { FieldComponent, InputDirective } from '../../shared/ui/field.component';
import { DayReportComponent } from './day-report.component';
import { PeriodReportComponent } from './period-report.component';

export type ReportView = 'day' | 'period';

/** The period a report opens on: the last 7 days up to the API's today, both included. */
export const PERIOD_DEFAULT_DAYS = 7;

/**
 * Reports, as a day or a period (chips). *Day*: the day report (UC-17) of any day with a menu, opening on the canteen's
 * today (from the API, D31); a day without a menu says so instead of an error. *Period* (route 30, step RP2): from and to,
 * the last 7 days up to the API's today when first shown, loaded the first time it is chosen. Dates the manager typed
 * before the API's today arrived are kept.
 */
@Component({
  selector: 'cc-reports-page',
  imports: [FormsModule, ButtonComponent, ChipComponent, FieldComponent, InputDirective, DayReportComponent, PeriodReportComponent],
  template: `
    <main class="mx-auto max-w-[1400px] px-4 py-6 md:px-8 md:py-10 xl:px-12">
      <h1 class="font-display text-4xl font-bold text-fg md:text-5xl" i18n="@@nav.reports">Reports</h1>
      <p class="mt-3 max-w-[65ch] text-base text-fg-muted" i18n="@@reports.intro">Portions cooked, ordered, collected, not collected and turned away sold out, on one day with a menu or over a period.</p>

      <div class="mt-6 flex flex-wrap gap-2" role="group" aria-label="Report over" i18n-aria-label="@@reports.over">
        <button ccChip type="button" [pressed]="view() === 'day'" (click)="show('day')" i18n="@@orders.day">Day</button>
        <button ccChip type="button" [pressed]="view() === 'period'" (click)="show('period')" i18n="@@reports.period">Period</button>
      </div>

      @if (view() === 'day') {
        <form (ngSubmit)="load()" class="mt-6 flex flex-wrap items-end gap-3">
          <cc-field label="Report date" i18n-label="@@reports.date" class="w-52"><input ccInput type="date" name="date" [(ngModel)]="date"></cc-field>
          <button ccButton type="submit" [disabled]="loading() || !date()">@if (loading()) { <ng-container i18n="@@reports.loading">Loading</ng-container> } @else { <ng-container i18n="@@reports.show">Show report</ng-container> }</button>
        </form>

        @if (error()) { <p role="alert" class="mt-8 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ error() }}</p> }
        @if (noMenu()) {
          <div class="mt-8 rounded-lg border border-dashed border-rim-strong bg-surface p-8">
            <p class="font-display text-xl font-bold text-fg" i18n="@@reports.noMenu">No menu was published for {{ format(noMenu()) }}.</p>
            <p class="mt-1 text-sm text-fg-muted" i18n="@@reports.noMenuHint">A report exists only for a day with a menu. Pick another date.</p>
          </div>
        }
        @if (report(); as shown) { <cc-day-report class="mt-10" [report]="shown" /> }
      } @else {
        <form (ngSubmit)="loadPeriod()" class="mt-6 flex flex-wrap items-end gap-3">
          <cc-field label="From" i18n-label="@@field.from" class="w-52"><input ccInput type="date" name="from" [(ngModel)]="from"></cc-field>
          <cc-field label="To" i18n-label="@@field.to" class="w-52"><input ccInput type="date" name="to" [(ngModel)]="to"></cc-field>
          <button ccButton type="submit" [disabled]="periodLoading() || !from() || !to()">@if (periodLoading()) { <ng-container i18n="@@reports.loading">Loading</ng-container> } @else { <ng-container i18n="@@reports.showPeriod">Show period</ng-container> }</button>
        </form>

        @if (periodError()) { <p role="alert" class="mt-8 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ periodError() }}</p> }
        @if (period(); as shown) { <cc-period-report class="mt-10" [report]="shown" /> }
      }
    </main>
  `
})
export class ReportsPageComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly reports = inject(ReportsApiService);
  protected readonly format = formatMenuDate;

  readonly view = signal<ReportView>('day');

  readonly date = signal('');
  readonly report = signal<DailyReport | null>(null);
  /** The date asked for when it has no menu; empty otherwise. */
  readonly noMenu = signal('');
  readonly loading = signal(false);
  readonly error = signal('');

  readonly from = signal('');
  readonly to = signal('');
  readonly period = signal<PeriodReport | null>(null);
  readonly periodLoading = signal(false);
  readonly periodError = signal('');
  /** The API's today once it answered: the period's default, and whether Period may load at once. */
  private readonly today = signal('');

  constructor() {
    inject(CanteenClockStore).load().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: settings => {
        this.today.set(settings.today);
        // A date the manager picked before the API answered stays (it overwrote one in CI, and the wrong day's report showed).
        if (!this.date()) this.date.set(settings.today);
        this.fillPeriod();
        this.load();
        if (this.view() === 'period') this.loadPeriod();
      },
      error: (error: unknown) => this.error.set(problemMessage(error, $localize`:@@menus.settingsFailed:The canteen settings could not be loaded.`))
    });
  }

  /** Switches the view; the period loads the first time it is shown. */
  show(view: ReportView): void {
    this.view.set(view);
    if (view === 'period' && !this.period() && !this.periodError()) this.loadPeriod();
  }

  load(): void {
    const date = this.date();
    if (!date || this.loading()) return;
    this.loading.set(true);
    this.error.set('');
    this.noMenu.set('');
    this.reports.getDaily(date).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: report => { this.report.set(report); this.loading.set(false); },
      error: (error: unknown) => {
        this.loading.set(false);
        this.report.set(null);
        if (problemCode(error) === 'DailyMenu.NotFound') this.noMenu.set(date);
        else this.error.set(problemMessage(error, $localize`:@@reports.loadFailed:The report could not be loaded. Try again.`));
      }
    });
  }

  loadPeriod(): void {
    const from = this.from();
    const to = this.to();
    if (!from || !to || this.periodLoading()) return;
    this.periodLoading.set(true);
    this.periodError.set('');
    this.reports.getPeriod(from, to).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: report => { this.period.set(report); this.periodLoading.set(false); },
      error: (error: unknown) => {
        this.periodLoading.set(false);
        this.period.set(null);
        this.periodError.set(problemMessage(error, $localize`:@@reports.periodFailed:The period report could not be loaded. Try again.`));
      }
    });
  }

  /** The last 7 days up to the API's today, for the fields the manager has not filled in yet. */
  private fillPeriod(): void {
    const today = this.today();
    if (!this.to()) this.to.set(today);
    if (!this.from()) this.from.set(addDays(today, -(PERIOD_DEFAULT_DAYS - 1)));
  }
}
