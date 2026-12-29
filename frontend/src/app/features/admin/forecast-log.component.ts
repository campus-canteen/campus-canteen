import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ForecastApiService } from '../../core/api/forecast-api.service';
import { problemMessage } from '../../core/api/api-error';
import { SAVE_FILE } from '../../core/export/csv';
import { CanteenClockStore } from '../../core/state/canteen-clock.store';
import { addDays } from '../../core/time/canteen-time';
import { IconComponent } from '../../shared/icon.component';
import { ButtonComponent } from '../../shared/ui/button.component';
import { FieldComponent, InputDirective } from '../../shared/ui/field.component';

/** How many canteen days the dates cover when the section opens, today included. */
export const FORECAST_LOG_DEFAULT_DAYS = 30;

/**
 * The forecast log for the administrator (D51, EX2; README §10.8): every forecast the manager asked for, the teacher's
 * AI log, saved as the API's CSV (`GET /api/v1/forecast/logs`, route 29) for the days chosen. The dates start as the last
 * 30 days up to the API's today (never the browser's); the API checks the range and its refusal shows here, where the
 * button is. The file is fetched with the sign-in cookie and saved through `SAVE_FILE`, as every export is.
 */
@Component({
  selector: 'cc-forecast-log',
  imports: [FormsModule, ButtonComponent, FieldComponent, InputDirective, IconComponent],
  template: `
    <section aria-labelledby="forecast-log-heading" class="rounded-lg border border-rim bg-surface p-4 lg:p-5">
      <h2 id="forecast-log-heading" class="font-display text-section font-bold text-fg" i18n="@@forecastLog.heading">Forecast log</h2>
      <p class="mt-2 max-w-[65ch] text-sm text-fg-muted" i18n="@@forecastLog.intro">Every demand forecast the manager asked for, with what it answered, as a CSV file. Days without a forecast give a file with only its header row.</p>
      <form (ngSubmit)="download()" novalidate class="mt-5 flex flex-wrap items-end gap-x-5 gap-y-4">
        <cc-field label="From" i18n-label="@@field.from" class="w-52"><input ccInput type="date" name="from" [(ngModel)]="from"></cc-field>
        <cc-field label="To" i18n-label="@@field.to" class="w-52"><input ccInput type="date" name="to" [(ngModel)]="to"></cc-field>
        <button ccButton variant="secondary" type="submit" [disabled]="downloading() || !complete()">
          <cc-icon name="download" />@if (downloading()) { <ng-container i18n="@@forecastLog.downloading">Downloading</ng-container> } @else { <ng-container i18n="@@forecastLog.download">Download CSV</ng-container> }
        </button>
      </form>
      <div aria-live="polite">
        @if (message()) { <p role="status" class="mt-4 rounded border border-ok/40 bg-ok-soft p-4 text-sm font-semibold text-ok">{{ message() }}</p> }
        @if (error()) { <p role="alert" class="mt-4 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ error() }}</p> }
      </div>
    </section>
  `,
  host: { class: 'block' }
})
export class ForecastLogComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly forecast = inject(ForecastApiService);
  private readonly save = inject(SAVE_FILE);

  readonly from = signal('');
  readonly to = signal('');
  readonly downloading = signal(false);
  readonly message = signal('');
  readonly error = signal('');
  readonly complete = computed(() => this.from() !== '' && this.to() !== '');

  constructor() {
    inject(CanteenClockStore).load().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      // Dates the administrator typed before the API answered stay (rule 8).
      next: settings => {
        if (!this.to()) this.to.set(settings.today);
        if (!this.from()) this.from.set(addDays(settings.today, 1 - FORECAST_LOG_DEFAULT_DAYS));
      },
      error: (error: unknown) => this.notify('', problemMessage(error, $localize`:@@forecastLog.settingsFailed:The canteen settings could not be loaded. Choose both dates.`))
    });
  }

  download(): void {
    if (this.downloading() || !this.complete()) return;
    this.downloading.set(true);
    this.notify('');
    this.forecast.getLog(this.from(), this.to()).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: file => {
        this.downloading.set(false);
        this.save(file.fileName, file.blob);
        const name = file.fileName;
        this.notify($localize`:@@forecastLog.saved:Saved ${name}:name:.`);
      },
      error: (error: unknown) => {
        this.downloading.set(false);
        this.notify('', problemMessage(error, $localize`:@@forecastLog.failed:The forecast log could not be downloaded. Try again.`));
      }
    });
  }

  /** One banner at a time: a success clears the last error and an error the last success. */
  private notify(message: string, error = ''): void {
    this.message.set(message);
    this.error.set(error);
  }
}
