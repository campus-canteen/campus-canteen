import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ReportsApiService } from '../../core/api/reports-api.service';
import { problemCode, problemMessage } from '../../core/api/api-error';
import { DailyReport } from '../../core/models/api.models';
import { CanteenClockStore } from '../../core/state/canteen-clock.store';
import { formatMenuDate } from '../../core/time/canteen-time';
import { ButtonComponent } from '../../shared/ui/button.component';
import { FieldComponent, InputDirective } from '../../shared/ui/field.component';
import { DayReportComponent } from './day-report.component';

/**
 * The day report (UC-17) of any day with a menu: it opens on the canteen's today (from the API, D31) and shows another
 * day when the manager picks its date (a date picked before the API's today arrives is kept). A day without a menu says so
 * instead of an error.
 */
@Component({
  selector: 'cc-reports-page',
  imports: [FormsModule, ButtonComponent, FieldComponent, InputDirective, DayReportComponent],
  template: `
    <main class="mx-auto max-w-[1400px] px-4 py-6 md:px-8 md:py-10 xl:px-12">
      <h1 class="font-display text-4xl font-bold text-fg md:text-5xl">Reports</h1>
      <p class="mt-3 max-w-[65ch] text-base text-fg-muted">Portions cooked, ordered, collected, not collected and turned away sold out on a day with a menu, and the orders in each pickup window.</p>

      <form (ngSubmit)="load()" class="mt-8 flex flex-wrap items-end gap-3">
        <cc-field label="Report date" class="w-52"><input ccInput type="date" name="date" [(ngModel)]="date"></cc-field>
        <button ccButton type="submit" [disabled]="loading() || !date()">{{ loading() ? 'Loading' : 'Show report' }}</button>
      </form>

      @if (error()) { <p role="alert" class="mt-8 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ error() }}</p> }
      @if (noMenu()) {
        <div class="mt-8 rounded-lg border border-dashed border-rim-strong bg-surface p-8">
          <p class="font-display text-xl font-bold text-fg">No menu was published for {{ format(noMenu()) }}.</p>
          <p class="mt-1 text-sm text-fg-muted">A report exists only for a day with a menu. Pick another date.</p>
        </div>
      }
      @if (report(); as shown) { <cc-day-report class="mt-10" [report]="shown" /> }
    </main>
  `
})
export class ReportsPageComponent {
  private readonly reports = inject(ReportsApiService);
  protected readonly format = formatMenuDate;

  readonly date = signal('');
  readonly report = signal<DailyReport | null>(null);
  /** The date asked for when it has no menu; empty otherwise. */
  readonly noMenu = signal('');
  readonly loading = signal(false);
  readonly error = signal('');

  constructor() {
    inject(CanteenClockStore).load().subscribe({
      // A date the manager picked before the API answered stays (it overwrote one in CI, and the wrong day's report showed).
      next: settings => { if (!this.date()) this.date.set(settings.today); this.load(); },
      error: (error: unknown) => this.error.set(problemMessage(error, 'The canteen settings could not be loaded.'))
    });
  }

  load(): void {
    const date = this.date();
    if (!date || this.loading()) return;
    this.loading.set(true);
    this.error.set('');
    this.noMenu.set('');
    this.reports.getDaily(date).subscribe({
      next: report => { this.report.set(report); this.loading.set(false); },
      error: (error: unknown) => {
        this.loading.set(false);
        this.report.set(null);
        if (problemCode(error) === 'DailyMenu.NotFound') this.noMenu.set(date);
        else this.error.set(problemMessage(error, 'The report could not be loaded. Try again.'));
      }
    });
  }
}
